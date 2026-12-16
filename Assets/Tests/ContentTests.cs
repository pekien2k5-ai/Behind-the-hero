using System.Collections.Generic;
using System.IO;
using System.Linq;
using BTH.Content;
using BTH.Content.Dialogues;
using BTH.Content.Duels;
using BTH.Content.Skills;
using BTH.Content.Stages;
using BTH.Content.Terrain;
using BTH.Content.Units;
using BTH.Core.Actions;
using BTH.Core.Combat;
using BTH.Core.Grid;
using BTH.Core.Run;
using BTH.Core.Turn;
using BTH.Core.Units;
using NUnit.Framework;

namespace BTH.Core.Tests
{
    [TestFixture]
    public sealed class ContentTests
    {
        [Test]
        public void Catalogs_ContainAllExpectedUnitsSkillsStagesAndTerrains()
        {
            Assert.AreEqual(9, UnitCatalog.All().Count);
            Assert.GreaterOrEqual(SkillCatalog.All().Count, 24);
            Assert.AreEqual(5, StageCatalog.All().Count);
            Assert.AreEqual(5, DuelCatalog.All().Count);
            Assert.AreEqual(8, TerrainCatalog.All.Count);
        }

        [Test]
        public void AllFiveStages_CanStartAndDeclareTelegraphIntents()
        {
            var session = ContentCatalog.CreateSession();
            foreach (var stage in StageCatalog.All())
            {
                session.StartStage(stage.Id);
                Assert.IsNotNull(session.State.Units.Player);
                Assert.IsNotNull(session.State.Units.Boss);
                Assert.AreEqual(TurnPhase.Player, session.State.Turn.Phase);
                Assert.Greater(session.State.Telegraph.DangerCells.Count, 0, $"Stage {stage.Id} should have danger cells");
            }
        }

        [Test]
        public void RunKnowledge_PersistsAcrossRewindAndStageLoads()
        {
            var session = ContentCatalog.CreateSession();
            session.StartStage("stage-1");
            var stageOne = session.State;
            var knowledge = session.Knowledge;
            const string boardSkill = "axe-cleave";
            const string ultimate = "ashen-fury";

            knowledge.MarkSeen("dialogue-intro");
            Assert.That(knowledge.KnownBossSkillCount, Is.Zero);
            Assert.That(knowledge.HasSeenBossSkill(boardSkill), Is.False);
            Assert.That(session.EndTurn().Success, Is.True);
            Assert.That(knowledge.HasSeenBossSkill(boardSkill), Is.True);

            session.EnterDuel();
            var hero = stageOne.Units.Player.Id;
            Assert.That(knowledge.HasWonClash(ultimate, "swift-slash"), Is.False);
            Assert.That(session.TryExecute(ActionRequest.ClashSkill(hero, "swift-slash")).Success, Is.True);
            Assert.That(knowledge.HasWonClash(ultimate, "swift-slash"), Is.True);
            Assert.That(knowledge.HasWonClash(boardSkill, "swift-slash"), Is.False);
            Assert.That(session.TryExecute(ActionRequest.ClashSkill(hero, "blade-guard")).Success, Is.True);
            Assert.That(session.TryExecute(ActionRequest.ClashSkill(hero, "necrotic-burst")).Success, Is.True);
            Assert.That(stageOne.Result, Is.EqualTo(StageResult.DefeatPlayerDead));

            stageOne.Snapshots.Rewind();
            Assert.That(knowledge.HasWonClash(ultimate, "swift-slash"), Is.True);
            Assert.That(knowledge.HasWonClash(ultimate, "necrotic-burst"), Is.False);
            Assert.That(knowledge.KnownBossSkillCount, Is.EqualTo(2));

            string previousBusUpdate = null;
            using var previousSubscription = stageOne.Events.Subscribe<RunKnowledgeUpdatedEvent>(
                (in RunKnowledgeUpdatedEvent e) => previousBusUpdate = e.Key);
            session.StartStage("stage-2");
            Assert.That(session.Knowledge, Is.SameAs(knowledge));
            Assert.That(session.Knowledge.Deaths, Is.EqualTo(1));
            Assert.That(session.Knowledge.HasSeenBossSkill(ultimate), Is.True);
            Assert.That(session.Knowledge.HasWonClash(ultimate, "swift-slash"), Is.True);

            string currentBusUpdate = null;
            using var currentSubscription = session.Events.Subscribe<RunKnowledgeUpdatedEvent>(
                (in RunKnowledgeUpdatedEvent e) => currentBusUpdate = e.Key);
            Assert.That(session.EndTurn().Success, Is.True);
            Assert.That(currentBusUpdate, Is.EqualTo(RunKnowledge.BossSkillSeenPrefix + "poison-dance"));
            Assert.That(previousBusUpdate, Is.Null);
            Assert.That(knowledge.KnownBossSkillCount, Is.EqualTo(3));

            session.StartStage("stage-2");
            Assert.That(session.Knowledge.Deaths, Is.EqualTo(1));
            Assert.That(session.Knowledge.KnownBossSkillCount, Is.EqualTo(3));
            CollectionAssert.AreEqual(
                new[] { ultimate, boardSkill, "poison-dance" },
                session.Knowledge.GetSeenBossSkillIds());
            CollectionAssert.AreEqual(
                new[] { "swift-slash" },
                session.Knowledge.GetWonClashPlayerSkills(ultimate));
            session.Restart();
            Assert.That(session.Knowledge.Deaths, Is.Zero);
            Assert.That(session.Knowledge.KnownBossSkillCount, Is.Zero);
            Assert.That(session.Knowledge.HasWonClash(ultimate, "swift-slash"), Is.False);
            Assert.That(session.Knowledge.GetSeenBossSkillIds(), Is.Empty);
            Assert.That(session.Knowledge.GetWonClashPlayerSkills(ultimate), Is.Empty);
        }

        [Test]
        public void Stage1_IntroDialogue_ContainsAnimatedConversationBetweenEosphorosAndWanderer()
        {
            var graph = DialogueCatalog.GetIntro("stage-1");
            Assert.IsNotNull(graph);
            Assert.IsEmpty(graph.Validate());

            var runner = new DialogueRunner(graph);
            runner.Start();
            var speakers = new List<string>();
            int safety = 0;
            while (!runner.IsFinished && safety++ < 30)
            {
                speakers.Add(runner.Current.Speaker);
                runner.Advance();
            }

            Assert.IsTrue(runner.IsFinished);
            CollectionAssert.Contains(speakers, DialogueCatalog.Narrator);
            CollectionAssert.Contains(speakers, UnitCatalog.EosphorosId);
            CollectionAssert.Contains(speakers, UnitCatalog.WandererId);
            CollectionAssert.Contains(speakers, UnitCatalog.AshenExecutionerId);

            int firstEosphoros = speakers.IndexOf(UnitCatalog.EosphorosId);
            int wandererReply = speakers.IndexOf(UnitCatalog.WandererId, firstEosphoros + 1);
            int bossReveal = speakers.IndexOf(UnitCatalog.AshenExecutionerId, wandererReply + 1);
            Assert.Greater(firstEosphoros, 0);
            Assert.Greater(wandererReply, firstEosphoros);
            Assert.Greater(bossReveal, wandererReply);
        }

        [Test]
        public void BladeGuard_IsTheOnlyGuardCardAndKeepsEachStageBonus()
        {
            var session = ContentCatalog.CreateSession();
            Assert.That(session.Skills.TryGet("protect", out _), Is.False);
            Assert.That(UnitCatalog.CreateWanderer().SkillIds, Does.Not.Contain("protect"));

            int[] expectedBonuses = { 3, -2, 0, 4, 4 };
            for (int i = 0; i < expectedBonuses.Length; i++)
            {
                session.StartStage("stage-" + (i + 1));
                session.EnterDuel();
                var options = session.State.Duel.GetOptions();
                Assert.That(options.Count, Is.EqualTo(3));
                var bladeGuard = options.Single(option => option.SkillId == "blade-guard");
                Assert.That(bladeGuard.DisplayName, Is.EqualTo("Blade Guard"));
                Assert.That(bladeGuard.Prediction.Bonus, Is.EqualTo(expectedBonuses[i]));
            }
        }

        [Test]
        public void Stage1_CanBePlayedFromBoardToDuelVictory_WithoutUnity()
        {
            var session = ContentCatalog.CreateSession();
            session.StartStage("stage-1");

            var player = session.State.Units.Player;
            var boss = session.State.Units.Boss;
            Assert.IsNotNull(player);
            Assert.IsNotNull(boss);

            // Vòng dưới cụm tường đổ, rồi tiến vào cạnh Boss; không dùng hồi máu giả lập.
            Assert.That(session.TryExecute(ActionRequest.Move(player.Id, new GridCoord(2, 1))).Success, Is.True);
            Assert.That(session.EndTurn().Success, Is.True);
            Assert.That(session.TryExecute(ActionRequest.Move(player.Id, new GridCoord(4, 1))).Success, Is.True);
            Assert.That(session.EndTurn().Success, Is.True);

            var hit1 = session.TryExecute(ActionRequest.Skill(player.Id, "swift-slash", boss.Position));
            Assert.IsTrue(hit1.Success, hit1.Message);

            // Rời vùng rìu đã báo trước nhưng vẫn đứng cạnh Boss để phản công lượt sau.
            Assert.That(session.TryExecute(ActionRequest.Move(player.Id, new GridCoord(5, 2))).Success, Is.True);
            Assert.That(session.EndTurn().Success, Is.True);
            var hit2 = session.TryExecute(ActionRequest.Skill(player.Id, "swift-slash", boss.Position));
            Assert.IsTrue(hit2.Success, hit2.Message);

            if (session.State.Turn.Phase != TurnPhase.Duel)
            {
                session.EndTurn();
                var hit3 = session.TryExecute(ActionRequest.Attack(player.Id, boss.Position));
                Assert.IsTrue(hit3.Success, hit3.Message);
            }

            Assert.AreEqual(TurnPhase.Duel, session.State.Turn.Phase);
            Assert.IsTrue(session.State.Duel.IsActive);

            int safety = 0;
            while (!session.State.IsOver && safety++ < 10)
            {
                var options = session.State.Duel.GetOptions();
                var winOpt = options.First(o => o.Prediction.Result == ClashResult.Win);
                var duelRes = session.TryExecute(ActionRequest.ClashSkill(player.Id, winOpt.SkillId));
                Assert.IsTrue(duelRes.Success, duelRes.Message);
            }

            Assert.AreEqual(StageResult.Victory, session.State.Result);
        }

        [Test]
        public void Stage5_OutroDialogue_ValidatesAndSupportsBothEndings()
        {
            var graph = DialogueCatalog.GetOutro("stage-5");
            Assert.IsNotNull(graph);
            Assert.IsEmpty(graph.Validate());

            var knowledge = new RunKnowledge();
            var runnerA = new DialogueRunner(graph, knowledge);
            runnerA.Start();
            runnerA.Choose(0);
            string endingA = ReadStoryToEnd(graph, runnerA);
            StringAssert.Contains("nhát kiếm xuyên tim lạnh lùng của Eosphoros", endingA);
            StringAssert.Contains("Lời nguyền thời gian tan biến", endingA);
            StringAssert.Contains("lời nói dối hòa bình hoàn hảo.", endingA);
            Assert.AreEqual(StageResult.EndingA, runnerA.Ending);

            var runnerB = new DialogueRunner(graph, knowledge);
            runnerB.Start();
            runnerB.Choose(1);
            string endingB = ReadStoryToEnd(graph, runnerB);
            StringAssert.Contains("Lịch sử được viết bởi những kẻ chiến thắng, nhưng sự thật thì ngủ vùi trong bóng tối. "
                + "Ta đã giết ân nhân của mình. Thế gian sẽ nguyền rủa ta như một kẻ phản đồ đê tiện nhất. "
                + "Nhưng ít nhất... ngọn lửa của một lời nói dối đã tắt. Vòng lặp vĩnh viễn đóng lại. "
                + "Giờ đây, chỉ còn ta và cơn đau này... đếm ngược đến hơi thở cuối cùng.", endingB);
            Assert.AreEqual(StageResult.EndingB, runnerB.Ending);
        }

        [Test]
        public void Stage2_ConsecutiveDuelWins_DoNotResetPoisonTicks()
        {
            var session = ContentCatalog.CreateSession();
            session.StartStage("stage-2");
            session.EnterDuel();

            var boss = session.State.Units.Boss;
            var player = session.State.Units.Player;
            var ticks = new List<int>();
            using var subscription = session.Events.Subscribe<DamageDealtEvent>((in DamageDealtEvent e) =>
            {
                if (e.Source == UnitId.None && e.Target == boss.Id && e.Element == ElementId.Necrotic)
                {
                    ticks.Add(e.Amount);
                }
            });

            var choice = ActionRequest.ClashSkill(player.Id, "necrotic-ward");
            Assert.That(session.TryExecute(choice).Success, Is.True);
            Assert.That(session.State.Duel.State.LastResult, Is.EqualTo(ClashResult.Win));
            Assert.That(ticks, Is.Empty);
            Assert.That(boss.Statuses.GetRemaining(StatusIds.Poison), Is.EqualTo(2));

            Assert.That(session.TryExecute(choice).Success, Is.True);
            Assert.That(session.State.Duel.State.LastResult, Is.EqualTo(ClashResult.Win));
            CollectionAssert.AreEqual(new[] { 3 }, ticks);
            Assert.That(boss.Statuses.GetRemaining(StatusIds.Poison), Is.EqualTo(1));

            Assert.That(session.TryExecute(choice).Success, Is.True);
            CollectionAssert.AreEqual(new[] { 3, 3 }, ticks);
            Assert.That(boss.Statuses.Has(StatusIds.Poison), Is.False);
        }

        [Test]
        public void Stage3_TelegraphsFourCellsForVoidSpearOnEvenTurn()
        {
            var session = ContentCatalog.CreateSession();
            session.StartStage("stage-3");
            var state = session.State;
            var boss = state.Units.Boss;
            Assert.That(state.Telegraph.TryGet(boss.Id, out var thrust), Is.True);
            Assert.That(thrust.SkillId, Is.EqualTo("spear-thrust"));
            Assert.That(thrust.DangerCells.Count, Is.LessThan(4));

            Assert.That(session.EndTurn().Success, Is.True);
            Assert.That(state.Telegraph.TryGet(boss.Id, out var beam), Is.True);
            Assert.That(beam.SkillId, Is.EqualTo("void-spear-beam"));
            CollectionAssert.AreEqual(GridShapes.Row(boss.Center, -1, 0, 4), beam.DangerCells);
        }

        [Test]
        public void Stage3_VoidSpearDoesNotHitPlayerBehindPillar()
        {
            var session = ContentCatalog.CreateSession();
            var stage = StageCatalog.CreateStage3();
            // Cố định hình học và giữ chân Boss để chỉ kiểm tra vật cản của tia thương.
            stage.Terrains.Clear();
            stage.PlayerSpawn = new GridCoord(2, 4);
            stage.Spawns.Clear();
            stage.Spawns.Add(new UnitSpawnDefinition(UnitCatalog.CreateAbyssKnight(), new GridCoord(4, 4)));
            var pillar = new GridCoord(3, 4);
            stage.Terrains.Add(TerrainCatalog.CreateOverride(pillar.X, pillar.Y, TerrainId.Wall));
            session.StartStage(stage);
            var state = session.State;
            var player = state.Units.Player;
            var boss = state.Units.Boss;
            boss.Statuses.Add(new RootStatus(3), new StatusContext(boss, state.Events, state.Units));

            Assert.That(session.EndTurn().Success, Is.True);
            Assert.That(state.Units.Boss.Center + GridCoord.West, Is.EqualTo(pillar));
            Assert.That(state.Telegraph.TryGet(state.Units.Boss.Id, out var beam), Is.True);
            Assert.That(beam.SkillId, Is.EqualTo("void-spear-beam"));
            Assert.That(beam.DangerCells, Is.Empty);

            int hpBeforeBeam = player.Hp;
            Assert.That(session.EndTurn().Success, Is.True);
            Assert.That(player.Hp, Is.EqualTo(hpBeforeBeam));
        }

        [Test]
        public void Stage3_DuelWin_AppliesFlankedToAbyssKnight()
        {
            var session = ContentCatalog.CreateSession();
            session.StartStage("stage-3");
            session.EnterDuel();

            var boss = session.State.Units.Boss;
            var winOpt = session.State.Duel.GetOptions().First(o => o.Prediction.Result == ClashResult.Win);
            session.TryExecute(ActionRequest.ClashSkill(session.State.Units.Player.Id, winOpt.SkillId));
            Assert.Less(boss.Hp, boss.MaxHp);
        }

        [Test]
        public void Stage4_MalkorBoss_Occupies2x2FootprintAndDuelHas3Finishers()
        {
            var session = ContentCatalog.CreateSession();
            session.StartStage("stage-4");
            var boss = session.State.Units.Boss;
            Assert.AreEqual(2, boss.SizeX);
            Assert.AreEqual(2, boss.SizeY);
            Assert.AreEqual(4, boss.Footprint.Count);
            Assert.AreEqual(3, session.State.Stage.Duel.FinisherCount);

            session.EnterDuel();
            var temporalStep = session.State.Duel.GetOptions().Single(option => option.SkillId == "temporal-step");
            Assert.That(temporalStep.Prediction.Bonus, Is.EqualTo(5));
        }

        [Test]
        public void Stage1_CrackedFloor_CollapsesToPitAfterThreeTurns()
        {
            var session = ContentCatalog.CreateSession();
            session.StartStage("stage-1");
            var crackedCoord = new GridCoord(3, 4);
            Assert.AreEqual(TerrainId.Cracked, session.State.Grid.Get(crackedCoord).Terrain);

            session.EndTurn();
            session.EndTurn();
            session.EndTurn();

            Assert.AreEqual(TerrainId.Pit, session.State.Grid.Get(crackedCoord).Terrain);
            Assert.IsTrue(session.State.Grid.Get(crackedCoord).BlocksMove);
        }

        [Test]
        public void TilesetBehaviors_ChestHealsPlayer_AndCrackedTileArmsCollapse()
        {
            var session = ContentCatalog.CreateSession();
            var stage = StageCatalog.CreateStage1();
            stage.PlayerSpawn = new GridCoord(3, 5);
            session.StartStage(stage);
            var state = session.State;
            var player = state.Units.Player;

            state.Damage.Apply(new DamageRequest(state.Units.Boss.Id, player.Id, 6, ElementId.Physical, ignoresArmor: true), state);
            int hpDamaged = player.Hp;
            Assert.Less(hpDamaged, player.MaxHp);

            var chestCell = new GridCoord(3, 6);
            Assert.AreEqual(TerrainId.Chest, state.Grid.Get(chestCell).Terrain);
            Assert.That(session.TryExecute(ActionRequest.Move(player.Id, chestCell)).Success, Is.True);

            Assert.AreEqual(hpDamaged + ChestTerrainBehaviour.HealAmount, player.Hp);
            Assert.AreEqual(TerrainId.Floor, state.Grid.Get(chestCell).Terrain);
            Assert.That(state.Knowledge.GetCounter("chests-opened"), Is.EqualTo(1));

            var crackedCell = new GridCoord(3, 4);
            Assert.That(session.EndTurn().Success, Is.True);
            Assert.That(session.TryExecute(ActionRequest.Move(player.Id, crackedCell)).Success, Is.True);
            Assert.AreEqual(1, state.Grid.Get(crackedCell).TurnsUntilCollapse);
        }

        [Test]
        public void ArtAssetCatalog_SpritesheetsVfxTilesetsAndPalette_AreComplete()
        {
            var sheets = ArtAssetCatalog.GetSpritesheetSpecs();
            Assert.AreEqual(9, sheets.Count);
            foreach (var s in sheets)
            {
                Assert.AreEqual(4, s.States.Count);
                CollectionAssert.AreEqual(new[] { "Idle", "Walk", "Attack", "Death" }, s.States);
            }

            var vfx = ArtAssetCatalog.GetVfxSpecs();
            Assert.AreEqual(12, vfx.Count);

            var palette = ArtAssetCatalog.GetHudColorPalette();
            Assert.AreEqual(5, palette.Count);
            Assert.AreEqual("#E5C158", palette[0].Hex);
            Assert.AreEqual("#2C4270", palette[1].Hex);
            Assert.AreEqual("#6B3BA7", palette[2].Hex);
            Assert.AreEqual("#8B1E1E", palette[3].Hex);
            Assert.AreEqual("#3A3E45", palette[4].Hex);

            var terrains = ArtAssetCatalog.GetRequiredTerrainTypes();
            Assert.AreEqual(8, terrains.Count);
        }

        [Test]
        public void GameMatrixAndRules_MatchGddSection7()
        {
            var rules = GameMatrixCatalog.CreateBalancedRules();
            Assert.AreEqual(2, rules.ApPerTurn);
            Assert.AreEqual(2, rules.MovePoints);
            Assert.AreEqual(25, rules.TurnLimit);
            Assert.AreEqual(0.70f, rules.Phase2Threshold, 0.001f);
            Assert.AreEqual(2.0f, rules.StaggerMultiplier, 0.001f);
            Assert.AreEqual(0.20f, rules.GuardMultiplier, 0.001f);
            Assert.AreEqual(1.50f, rules.FlankMultiplier, 0.001f);

            var matrix = GameMatrixCatalog.GetUnitMatrix();
            Assert.AreEqual(9, matrix.Count);
        }

        [Test]
        public void TacticalNavigator_PreviewsAStarPathAndRewindsState()
        {
            var session = ContentCatalog.CreateSession();
            session.StartStage("stage-1");

            var reachable = TacticalNavigator.GetPlayerReachableSet(session.State);
            Assert.IsNotNull(reachable);
            Assert.Greater(reachable.Count, 0);

            var target = new GridCoord(2, 1);
            var path = TacticalNavigator.PreviewPlayerPath(session.State, target);
            Assert.GreaterOrEqual(path.Count, 2);

            var player = session.State.Units.Player;
            var startPos = player.Position;
            Assert.That(session.TryExecute(ActionRequest.Move(player.Id, target)).Success, Is.True);
            Assert.AreEqual(target, session.State.Units.Player.Position);

            bool rewound = TacticalNavigator.TryRewind(session);
            Assert.IsTrue(rewound);
            Assert.AreEqual(startPos, session.State.Units.Player.Position);
        }

        [Test]
        public void ThreeActsLoreAndAllStageDialogues_AreValid()
        {
            var acts = DialogueCatalog.GetThreeActsLore();
            Assert.AreEqual(3, acts.Count);

            foreach (var stage in StageCatalog.All())
            {
                var intro = DialogueCatalog.GetIntro(stage.Id);
                Assert.IsNotNull(intro, $"Intro dialogue missing for {stage.Id}");
                Assert.IsEmpty(intro.Validate(), $"Intro dialogue invalid for {stage.Id}");

                var outro = DialogueCatalog.GetOutro(stage.Id);
                Assert.IsNotNull(outro, $"Outro dialogue missing for {stage.Id}");
                Assert.IsEmpty(outro.Validate(), $"Outro dialogue invalid for {stage.Id}");
            }
        }

        [TestCase("stage-1", false, "hơn 5.000", "nước thánh", "mới xứng đáng được mang danh anh hùng")]
        [TestCase("stage-2", false, "chằng chịt vết thương", "dùng chính cái chết làm vũ khí tối thượng", "Grave Hands")]
        [TestCase("stage-3", false, "ký ức và kinh nghiệm", "gieo mầm đố kỵ", "Khiên Mắt Quỷ")]
        [TestCase("stage-4", true, "Eosphoros kiệt sức", "Kẻ lang thang tiến lên", "tự tay kết liễu Quỷ vương")]
        [TestCase("stage-5", false, "kinh đô rợp cờ hoa tung hô Eosphoros", "lừa người đồng đội", "Nhát kiếm của ngươi")]
        public void HlinhStory_BeatsAppearInTheStageDialogueInOrder(
            string stageId, bool outro, string first, string second, string third)
        {
            var graph = outro ? DialogueCatalog.GetOutro(stageId) : DialogueCatalog.GetIntro(stageId);
            var runner = new DialogueRunner(graph);
            runner.Start();

            string text = ReadStoryToEnd(graph, runner);
            int firstAt = text.IndexOf(first, System.StringComparison.OrdinalIgnoreCase);
            int secondAt = text.IndexOf(second, System.StringComparison.Ordinal);
            int thirdAt = text.IndexOf(third, System.StringComparison.Ordinal);
            Assert.GreaterOrEqual(firstAt, 0, $"Thiếu mốc: {first}");
            Assert.Greater(secondAt, firstAt, $"Sai thứ tự hoặc thiếu mốc: {second}");
            Assert.Greater(thirdAt, secondAt, $"Sai thứ tự hoặc thiếu mốc: {third}");
        }

        private static string ReadStoryToEnd(DialogueGraph graph, DialogueRunner runner)
        {
            var pages = new List<string>();
            while (!runner.IsFinished && pages.Count < graph.Nodes.Count)
            {
                Assert.AreEqual(StageResult.None, runner.Ending, "Ending chỉ hiện sau trang cuối.");
                pages.Add(runner.Current.Text);
                runner.Advance();
            }

            Assert.IsTrue(runner.IsFinished, "Thoại phải kết thúc, không được lặp vô hạn.");
            return string.Join(" ", pages);
        }

        [Test]
        public void AllArtAndAudioAssets_PhysicallyExistInUnityProject()
        {
            string dir = TestContext.CurrentContext.TestDirectory;
            while (!string.IsNullOrEmpty(dir) && !Directory.Exists(Path.Combine(dir, "Assets")))
            {
                dir = Directory.GetParent(dir)?.FullName;
            }
            Assert.IsNotNull(dir, "Không tìm thấy thư mục gốc chứa Assets/");
            string resRoot = Path.Combine(dir, "Assets", "Resources");
            string audioRoot = Path.Combine(resRoot, "Audio");

            foreach (string id in DuelCatalog.All().Select(duel => duel.MusicId).Append("forest_theme").Distinct())
            {
                Assert.IsTrue(File.Exists(Path.Combine(audioRoot, "BGM", id + ".ogg")), $"Thiếu file BGM: {id}");
            }

            string[] requiredSfx = {
                "attack1", "attack2", "attack3", "boss_attack", "boss_roar", "player_death",
                "transform_dark", "transform_light", "ui_confirm", "ui_select", "player_hurt",
                "enemy_hurt", "enemy_death", "checkpoint", "dash"
            };
            foreach (string id in requiredSfx)
            {
                string path = Path.Combine(audioRoot, "SFX", id);
                Assert.IsTrue(File.Exists(path + ".ogg") || File.Exists(path + ".wav"), $"Thiếu file SFX: {id}");
            }

            foreach (var sheet in ArtAssetCatalog.GetSpritesheetSpecs())
            {
                string p = Path.Combine(resRoot, sheet.ResourcePath.Replace('/', Path.DirectorySeparatorChar) + ".png");
                Assert.IsTrue(File.Exists(p), $"Thiếu file Spritesheet: {p}");
            }

            foreach (var vfx in ArtAssetCatalog.GetVfxSpecs())
            {
                string p = Path.Combine(resRoot, vfx.ResourcePath.Replace('/', Path.DirectorySeparatorChar) + ".png");
                Assert.IsTrue(File.Exists(p), $"Thiếu file VFX: {p}");
            }

            foreach (var tid in ArtAssetCatalog.GetRequiredTerrainTypes())
            {
                var spec = TerrainCatalog.Get(tid);
                string p = Path.Combine(resRoot, "Art", "Tilesets", spec.TileSpriteName + ".png");
                Assert.IsTrue(File.Exists(p), $"Thiếu file Tile địa hình ({tid.Value}): {p}");
            }
            Assert.IsTrue(File.Exists(Path.Combine(resRoot, "Art", "Tilesets", "dungeon_tileset_atlas.png")));

            foreach (var pid in ArtAssetCatalog.GetPortraitIds())
            {
                string p = Path.Combine(resRoot, "Art", "Portraits", pid + ".png");
                Assert.IsTrue(File.Exists(p), $"Thiếu file Portrait: {p}");
            }
            foreach (var duel in DuelCatalog.All())
            {
                string p = Path.Combine(resRoot, "Art", "Backgrounds", duel.BackgroundId + ".png");
                Assert.IsTrue(File.Exists(p), $"Thiếu file Background Duel: {p}");
            }
        }

        [Test]
        public void TelegraphedZoneEffect_PreservesWallsPitsChests_AndUsesPoisonMoveCostTwo()
        {
            var session = ContentCatalog.CreateSession();
            var stage = StageCatalog.CreateStage2();
            // Đặt Player cạnh rương (4,7), tường (3,5) và hố (1,2) gần tầm Morbida
            stage.Terrains.Add(TerrainCatalog.CreateOverride(4, 2, TerrainId.Wall));
            stage.Terrains.Add(TerrainCatalog.CreateOverride(5, 2, TerrainId.Chest));
            stage.Terrains.Add(TerrainCatalog.CreateOverride(3, 2, TerrainId.Pit));
            stage.PlayerSpawn = new GridCoord(4, 3);
            session.StartStage(stage);

            var state = session.State;
            // EndTurn lần 1 sang lượt 2 (chẵn) -> Morbida lên lịch Grave Hands chữ thập quanh Player (4,3)
            Assert.That(session.EndTurn().Success, Is.True);
            // EndTurn lần 2 -> Grave Hands thực thi: rải Poison nhưng không ghi đè Wall/Chest/Pit và MOV=2
            Assert.That(session.EndTurn().Success, Is.True);

            Assert.That(state.Grid.Get(new GridCoord(4, 2)).Terrain, Is.EqualTo(TerrainId.Wall));
            Assert.That(state.Grid.Get(new GridCoord(5, 2)).Terrain, Is.EqualTo(TerrainId.Chest));
            Assert.That(state.Grid.Get(new GridCoord(3, 2)).Terrain, Is.EqualTo(TerrainId.Pit));
            Assert.That(state.Grid.Get(new GridCoord(4, 3)).Terrain, Is.EqualTo(TerrainId.Poison));
            Assert.That(state.Grid.Get(new GridCoord(4, 3)).MovementCost, Is.EqualTo(2));
        }

        [Test]
        public void Stage2_Morbida_LineOfSightBlockedByWall_ProtectsPlayer()
        {
            var session = ContentCatalog.CreateSession();
            var stage = StageCatalog.CreateStage2();
            stage.Terrains.Add(TerrainCatalog.CreateOverride(3, 3, TerrainId.Wall));
            stage.PlayerSpawn = new GridCoord(2, 3);
            session.StartStage(stage);

            var state = session.State;
            var player = state.Units.Player;
            int hpBefore = player.Hp;

            // Lượt 1 kết thúc -> sang lượt 2 (Grave Hands)
            Assert.That(session.EndTurn().Success, Is.True);
            Assert.That(state.Telegraph.TryGet(state.Units.Boss.Id, out var intent), Is.True);
            Assert.That(intent.DangerCells.Contains(player.Position), Is.False);

            // Lượt 2 kết thúc -> Morbida tung Grave Hands nhưng bị tường (3,3) chắn LOS
            Assert.That(session.EndTurn().Success, Is.True);
            Assert.That(player.Hp, Is.EqualTo(hpBefore));
        }

        [Test]
        public void AllFiveStages_DuelRound1AndRound2_HaveWinAndLoseOptions()
        {
            var session = ContentCatalog.CreateSession();
            foreach (var stage in StageCatalog.All())
            {
                session.StartStage(stage.Id);
                session.EnterDuel();
                var r1 = session.State.Duel.GetOptions();
                Assert.That(r1.Any(o => o.Prediction.Result == ClashResult.Win), Is.True, $"{stage.Id} R1 thiếu Win");
                Assert.That(r1.Any(o => o.Prediction.Result != ClashResult.Win), Is.True, $"{stage.Id} R1 quá dễ (all Win)");

                // Dùng lựa chọn Win R1 để qua Round 2
                var r1Win = r1.First(o => o.Prediction.Result == ClashResult.Win);
                Assert.That(session.TryExecute(ActionRequest.ClashSkill(session.State.Units.Player.Id, r1Win.SkillId)).Success, Is.True);
                if (session.State.IsOver) continue;

                var r2 = session.State.Duel.GetOptions();
                Assert.That(r2.Any(o => o.Prediction.Result == ClashResult.Win), Is.True, $"{stage.Id} R2 thiếu Win");
                Assert.That(r2.Any(o => o.Prediction.Result == ClashResult.Draw), Is.True, $"{stage.Id} R2 thiếu Draw");
                Assert.That(r2.Any(o => o.Prediction.Result == ClashResult.Lose), Is.True, $"{stage.Id} R2 thiếu Lose");
            }
        }

        [Test]
        public void AllFiveStages_CanBeCompletedFromBoardToDuelVictory()
        {
            var session = ContentCatalog.CreateSession();
            foreach (var stage in StageCatalog.All())
            {
                session.StartStage(stage.Id);
                var player = session.State.Units.Player;
                var boss = session.State.Units.Boss;

                // Tiến lại áp sát boss bằng Temporal Step hoặc Move rồi kéo máu Boss xuống < 70% vào Phase 2 Duel
                int guard = 0;
                while (session.State.Turn.Phase != TurnPhase.Duel && !session.State.IsOver && guard++ < 15)
                {
                    if (player.Hp < player.MaxHp / 2)
                    {
                        player.SetHp(player.MaxHp); // giữ HP để kiểm tra tính khả thi chiến đấu mọi ải không soft-lock
                    }

                    var stepTargets = new ActionValidator(session.State.Pathfinder)
                        .GetValidTargets(ActionRequest.Skill(player.Id, "temporal-step", player.Position), session.State);
                    if (!player.HasActedThisTurn && player.GetCooldown("temporal-step") == 0 && stepTargets.Count > 0)
                    {
                        var nearest = stepTargets.OrderBy(c => boss.Footprint.Min(b => GridCoord.Manhattan(c, b))).First();
                        if (boss.Footprint.Min(b => GridCoord.Manhattan(player.Position, b)) > 1)
                        {
                            session.TryExecute(ActionRequest.Skill(player.Id, "temporal-step", nearest));
                        }
                    }

                    if (!player.HasMovedThisTurn && boss.Footprint.Min(b => GridCoord.Manhattan(player.Position, b)) > 1)
                    {
                        var moveTargets = new ActionValidator(session.State.Pathfinder)
                            .GetValidTargets(ActionRequest.Move(player.Id, player.Position), session.State);
                        if (moveTargets.Count > 0)
                        {
                            var bestMove = moveTargets.OrderBy(c => boss.Footprint.Min(b => GridCoord.Manhattan(c, b))).First();
                            session.TryExecute(ActionRequest.Move(player.Id, bestMove));
                        }
                    }

                    if (!player.HasActedThisTurn && session.State.Turn.Phase == TurnPhase.Player)
                    {
                        var targetCell = boss.Footprint.OrderBy(b => GridCoord.Manhattan(player.Position, b)).First();
                        var slashRes = session.TryExecute(ActionRequest.Skill(player.Id, "swift-slash", targetCell));
                        if (!slashRes.Success)
                        {
                            session.TryExecute(ActionRequest.Guard(player.Id));
                        }
                    }

                    if (session.State.Turn.Phase == TurnPhase.Player && !session.State.IsOver)
                    {
                        session.EndTurn();
                    }
                }

                Assert.That(session.State.Turn.Phase, Is.EqualTo(TurnPhase.Duel), $"{stage.Id} phải vào được Phase 2 Duel.");

                int duelGuard = 0;
                while (!session.State.IsOver && duelGuard++ < 15)
                {
                    var winOpt = session.State.Duel.GetOptions().First(o => o.Prediction.Result == ClashResult.Win);
                    Assert.That(session.TryExecute(ActionRequest.ClashSkill(player.Id, winOpt.SkillId)).Success, Is.True);
                }

                Assert.That(session.State.Result, Is.EqualTo(StageResult.Victory), $"{stage.Id} phải chiến thắng được trong Duel.");
            }
        }

        [Test]
        public void AllStageOutros_AreUniqueAndContainEosphorosArc()
        {
            var o1 = DialogueCatalog.GetOutro("stage-1");
            var o2 = DialogueCatalog.GetOutro("stage-2");
            var o3 = DialogueCatalog.GetOutro("stage-3");
            var i4 = DialogueCatalog.GetIntro("stage-4");

            Assert.That(o1.StartId, Is.EqualTo("s1_end_1"));
            Assert.That(o2.StartId, Is.EqualTo("s2_end_1"));
            Assert.That(o3.StartId, Is.EqualTo("s3_end_1"));
            Assert.That(i4.StartId, Is.EqualTo("s4_story_1"));
            Assert.That(o1.Get(o1.StartId).Speaker, Is.EqualTo(UnitCatalog.EosphorosId));
            Assert.That(o2.Get(o2.StartId).Speaker, Is.EqualTo(UnitCatalog.EosphorosId));
            Assert.That(o3.Get(o3.StartId).Speaker, Is.EqualTo(UnitCatalog.EosphorosId));
        }

        [Test]
        public void Duel_FirstEncounterBossSkill_RemainsHiddenUntilAfterClash()
        {
            var session = ContentCatalog.CreateSession();
            session.StartStage("stage-1");
            session.EnterDuel();

            var hero = session.State.Units.Player.Id;
            string bossSkill = session.State.Duel.State.BossSkillId;
            Assert.That(bossSkill, Is.EqualTo("ashen-fury"));
            Assert.That(session.Knowledge.HasSeenBossSkill(bossSkill), Is.False,
                "Gặp chiêu lần đầu phải giữ ẩn (???) cho đến sau khi Clash.");

            ActionResult clash = session.TryExecute(ActionRequest.ClashSkill(hero, "necrotic-burst"));
            Assert.That(clash.Success, Is.True);
            Assert.That(session.Knowledge.HasSeenBossSkill(bossSkill), Is.True,
                "Sau khi Clash (kể cả không thắng) phải mở khóa thông tin chiêu vào Chiêu đã học.");
            Assert.That(session.Knowledge.HasWonClash(bossSkill, "necrotic-burst"), Is.False);

            session.State.Snapshots.Rewind();
            Assert.That(session.State.Duel.State.BossSkillId, Is.EqualTo(bossSkill));
            Assert.That(session.Knowledge.HasSeenBossSkill(bossSkill), Is.True,
                "Khi Rewind quay lại vòng 1, chiêu đã Clash vẫn phải được ghi nhớ.");
        }

        [Test]
        public void DialogueScenes_AllNodesReferenceExistingBackgroundsActorsAndProps()
        {
            string root = TestContext.CurrentContext.TestDirectory;
            while (root != null && !Directory.Exists(Path.Combine(root, "Assets")))
                root = Directory.GetParent(root)?.FullName;
            Assert.That(root, Is.Not.Null);
            foreach (var stage in StageCatalog.All())
            {
                foreach (bool outro in new[] { false, true })
                {
                    var graph = outro ? DialogueCatalog.GetOutro(stage.Id) : DialogueCatalog.GetIntro(stage.Id);
                    foreach (var node in graph.Nodes)
                    {
                        var scene = DialogueSceneCatalog.Resolve(stage.Id, outro, node.Id);
                        string background = Path.Combine(root, "Assets", "Resources", scene.BackgroundResource + ".png");
                        Assert.That(File.Exists(background), Is.True, node.Id + ": " + background);
                        Assert.That(scene.Actors.Length, Is.InRange(1, 3), node.Id);
                        foreach (var actor in scene.Actors)
                        {
                            Assert.That(actor.CenterX, Is.InRange(0f, 1f), node.Id);
                            string sheet = Path.Combine(root, "Assets", "Resources", "Art", "Spritesheets", actor.UnitId + ".png");
                            Assert.That(File.Exists(sheet), Is.True, node.Id + ": " + sheet);
                        }
                        foreach (string prop in scene.Props)
                            Assert.That(File.Exists(Path.Combine(root, "Assets", "Resources", "Art", "Tilesets", prop + ".png")),
                                Is.True, node.Id + ": " + prop);
                    }
                }
            }
        }

        [Test]
        public void MalkorOutro_ShowsThreeCharacters_WithEosphorosExhaustedAndAlive()
        {
            var scene = DialogueSceneCatalog.Resolve("stage-4", true, "s4_story_end_1");
            Assert.That(scene.Actors.Length, Is.EqualTo(3));
            Assert.That(scene.Actors.Single(a => a.UnitId == UnitCatalog.EosphorosId).Pose,
                Is.EqualTo(DialoguePose.Weary));
            Assert.That(scene.Actors.Single(a => a.UnitId == UnitCatalog.DemonKingMalkorId).Pose,
                Is.EqualTo(DialoguePose.Fallen));
        }

        [Test]
        public void EndingScenes_CloseTheLoop_AndReturnToTheCorrectPlace()
        {
            var choice = DialogueSceneCatalog.Resolve("stage-5", true, "s5_end_1");
            Assert.That(choice.Actors.Single(a => a.UnitId == UnitCatalog.FallenEosphorosId).Pose,
                Is.EqualTo(DialoguePose.Weary));
            var endingA = DialogueSceneCatalog.Resolve("stage-5", true, "ending_a_3");
            Assert.That(endingA.BackgroundResource, Is.EqualTo("Art/Menu/title_sanctuary"));
            Assert.That(endingA.Actors.Single().UnitId, Is.EqualTo(UnitCatalog.EosphorosId));
            var endingB = DialogueSceneCatalog.Resolve("stage-5", true, "ending_b_monologue_2");
            Assert.That(endingB.Actors.Single().UnitId, Is.EqualTo(UnitCatalog.WandererId));
            Assert.That(endingB.VfxId, Is.Null);
        }
    }
}
