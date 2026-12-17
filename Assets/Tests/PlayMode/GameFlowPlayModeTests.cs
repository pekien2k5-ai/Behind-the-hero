using System.Collections;
using System.Linq;
using BTH.Core.Actions;
using BTH.Core.Combat;
using BTH.Core.Grid;
using BTH.Core.Run;
using BTH.Core.Turn;
using BTH.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BTH.PlayMode.Tests
{
    [TestFixture]
    public sealed class GameFlowPlayModeTests
    {
        private GameBootstrap _boot;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            var existing = Object.FindAnyObjectByType<GameBootstrap>();
            if (existing != null)
            {
                Object.Destroy(existing.gameObject);
                yield return null;
            }

            var go = new GameObject("BTH_PlayModeTestBootstrap");
            _boot = go.AddComponent<GameBootstrap>();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            if (_boot != null)
            {
                Object.Destroy(_boot.gameObject);
                _boot = null;
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator FullFlow_MainMenu_Modals_Cutscene_Board_Pause_DuelHint_Codex_Reset()
        {
            Assert.That(_boot.ScreenState, Is.EqualTo(AppScreenState.MainMenu));
            Assert.That(_boot.HasActiveRun, Is.False);

            _boot.ToggleLoreModal();
            Assert.That(_boot.ShowLoreModal, Is.True);
            _boot.ToggleTutorialModal();
            Assert.That(_boot.ShowLoreModal, Is.False);
            Assert.That(_boot.ShowTutorialModal, Is.True);
            _boot.ToggleTutorialModal();
            Assert.That(_boot.ShowTutorialModal, Is.False);

            _boot.StartNewGame();
            yield return null;
            Assert.That(_boot.ScreenState, Is.EqualTo(AppScreenState.Cutscene));
            Assert.That(_boot.HasActiveRun, Is.True);
            Assert.That(_boot.ActiveDialogue, Is.Not.Null);

            _boot.SkipCutscene();
            yield return null;
            Assert.That(_boot.ScreenState, Is.EqualTo(AppScreenState.Playing));
            Assert.That(_boot.Session.State.Turn.Phase, Is.EqualTo(TurnPhase.Player));

            // EndTurn để Boss dùng axe-cleave và ghi vào RunKnowledge
            Assert.That(_boot.Session.EndTurn().Success, Is.True);
            Assert.That(_boot.Session.Knowledge.HasSeenBossSkill("axe-cleave"), Is.True);

            // Pause đóng băng timeScale
            _boot.TogglePause();
            Assert.That(_boot.IsPaused, Is.True);
            Assert.That(Time.timeScale, Is.EqualTo(0f));
            _boot.TogglePause();
            Assert.That(_boot.IsPaused, Is.False);
            Assert.That(Time.timeScale, Is.GreaterThan(0f));

            // Vào Phase 2 Duel: mặc định Hint OFF và chiêu Boss đầu tiên chưa được giải mã (???)
            _boot.Session.EnterDuel();
            yield return null;
            Assert.That(_boot.Session.State.Duel.IsActive, Is.True);
            Assert.That(_boot.ShowDuelHint, Is.False);
            string bossSkill = _boot.Session.State.Duel.State.BossSkillId;
            Assert.That(_boot.Session.Knowledge.HasSeenBossSkill(bossSkill), Is.False);

            var opts = _boot.Session.State.Duel.GetOptions();
            Assert.That(opts.Any(o => o.SkillId == "protect"), Is.False);
            Assert.That(opts.Any(o => o.SkillId == "blade-guard"), Is.True);

            _boot.ToggleDuelHint();
            Assert.That(_boot.ShowDuelHint, Is.True);

            // Thắng Clash Round 1 -> giải mã chiêu Boss & lưu khắc chế
            var player = _boot.Session.State.Units.Player;
            Assert.That(_boot.Session.TryExecute(ActionRequest.ClashSkill(player.Id, "blade-guard")).Success, Is.True);
            Assert.That(_boot.Session.Knowledge.HasSeenBossSkill(bossSkill), Is.True);
            Assert.That(_boot.Session.Knowledge.HasWonClash(bossSkill, "blade-guard"), Is.True);

            // Mở Sổ tay Chiêu đã học
            _boot.ToggleLearnedSkillsModal();
            Assert.That(_boot.ShowLearnedSkillsModal, Is.True);
            _boot.ToggleLearnedSkillsModal();

            // Sang ải 5 vẫn giữ ký ức
            int knownBefore = _boot.Session.Knowledge.KnownBossSkillCount;
            _boot.LoadStage("stage-5", playIntro: false);
            Assert.That(_boot.Session.Knowledge.KnownBossSkillCount, Is.EqualTo(knownBefore));

            // ResetRun xóa ký ức sạch sẽ
            _boot.ResetRun();
            yield return null;
            Assert.That(_boot.Session.Knowledge.Deaths, Is.Zero);
            Assert.That(_boot.Session.Knowledge.KnownBossSkillCount, Is.Zero);
        }

        [UnityTest]
        public IEnumerator AllStages_RenderActualHazardsWithoutCheckerboardTrapAppearance()
        {
            foreach (var stage in BTH.Content.Stages.StageCatalog.All())
            {
                _boot.LoadStage(stage.Id, playIntro: false);
                yield return null;

                var state = _boot.Session.State;
                var board = GameObject.Find("BoardRoot").transform;
                var floorTextures = new System.Collections.Generic.HashSet<Texture2D>();
                var trapTexture = Resources.Load<Texture2D>("Art/Tilesets/trap_spikes");
                Assert.That(trapTexture, Is.Not.Null);
                int actualTraps = 0;
                int renderedTraps = 0;

                for (int y = 0; y < state.Grid.Height; y++)
                {
                    for (int x = 0; x < state.Grid.Width; x++)
                    {
                        var coord = new GridCoord(x, y);
                        var cell = state.Grid.Get(coord);
                        var tile = board.Find("Tile_" + x + "_" + y).GetComponent<SpriteRenderer>();
                        Assert.That(tile.enabled, Is.True, stage.Id + " " + coord);
                        Assert.That(tile.sprite, Is.Not.Null, stage.Id + " " + coord);
                        var texture = tile.sprite.texture;

                        if (cell.Terrain == BTH.Content.Terrain.TerrainCatalog.SpikeTrap) actualTraps++;
                        else Assert.That(texture.name.Contains("spike"), Is.False,
                            stage.Id + " " + coord + ": ô không phải bẫy chông nhưng hiện hình chông.");
                        if (texture == trapTexture) renderedTraps++;

                        if (cell.Terrain == TerrainId.Floor)
                        {
                            floorTextures.Add(texture);
                            Assert.That(texture.name.Contains("grate"), Is.False,
                                "Sàn thường không được hiển thị như lưới bẫy: " + stage.Id + " " + coord);
                        }
                    }
                }

                Assert.That(renderedTraps, Is.EqualTo(actualTraps), stage.Id);
                Assert.That(floorTextures.Count, Is.EqualTo(1),
                    "Sàn cùng loại không được xen kẽ hình theo ô chẵn/lẻ: " + stage.Id);
            }
        }

        [UnityTest]
        public IEnumerator Victory_OutroFinishesBeforeResult_AndRewindAllowsOutroAgain()
        {
            _boot.LoadStage("stage-1", playIntro: false);
            _boot.Session.EnterDuel();
            WinCurrentDuel();
            Assert.That(_boot.HasActiveDialogue, Is.True);
            Assert.That(_boot.CanShowStageResult, Is.False);

            _boot.SkipCutscene();
            Assert.That(_boot.HasActiveDialogue, Is.False);
            Assert.That(_boot.CanShowStageResult, Is.True);
            _boot.Session.State.Snapshots.Rewind();
            Assert.That(_boot.ScreenState, Is.EqualTo(AppScreenState.Playing));
            Assert.That(_boot.ActiveDialogue, Is.Null);
            Assert.That(_boot.Session.State.IsOver, Is.False);

            WinCurrentDuel();
            Assert.That(_boot.HasActiveDialogue, Is.True);
            Assert.That(_boot.ActiveDialogue.Current.Id, Is.EqualTo("s1_end_1"));
            Assert.That(_boot.CanShowStageResult, Is.False);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Stage5_EndingA_StaysInteractiveAfterVictory()
        {
            yield return CompleteEnding(0, StageResult.EndingA);
        }

        [UnityTest]
        public IEnumerator Stage5_EndingB_StaysInteractiveAfterVictory()
        {
            yield return CompleteEnding(1, StageResult.EndingB);
        }

        private IEnumerator CompleteEnding(int choice, StageResult ending)
        {
            _boot.LoadStage("stage-5", playIntro: false);
            _boot.Session.EnterDuel();
            WinCurrentDuel();
            Assert.That(_boot.HasActiveDialogue, Is.True);
            Assert.That(_boot.CanShowStageResult, Is.False);
            Assert.That(_boot.ActiveDialogue.Current.Choices.Count, Is.EqualTo(2));

            // Space hoàn tất dòng chữ của node lựa chọn, sau đó mới nhận phím số hoặc nút bấm.
            _boot.AdvanceOrCompleteCutscene();
            Assert.That(_boot.Cutscene.IsLineComplete, Is.True);
            _boot.ChooseCutsceneOption(choice);
            _boot.SkipCutscene();
            Assert.That(_boot.Session.State.Result, Is.EqualTo(ending));
            Assert.That(_boot.ActiveDialogue, Is.Null);
            Assert.That(_boot.CanShowStageResult, Is.True);
            string finalActor = ending == StageResult.EndingA ? "eosphoros" : "wanderer";
            Assert.That(_boot.Cutscene.Scene.Actors.Single().UnitId, Is.EqualTo(finalActor));
            Assert.That(_boot.Cutscene.Scene.BackgroundResource, Is.EqualTo("Art/Menu/title_sanctuary"));
            yield return null;
        }

        [UnityTest]
        public IEnumerator PausedDialogue_RejectsAdvanceAndSkip()
        {
            _boot.StartNewGame();
            string node = _boot.ActiveDialogue.Current.Id;
            _boot.SetPaused(true);
            _boot.AdvanceOrCompleteCutscene();
            _boot.SkipCutscene();
            Assert.That(_boot.ActiveDialogue.Current.Id, Is.EqualTo(node));
            Assert.That(_boot.Cutscene.IsLineComplete, Is.False);
            _boot.SetPaused(false);
            _boot.AdvanceOrCompleteCutscene();
            Assert.That(_boot.Cutscene.IsLineComplete, Is.True);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Stage2_MorbidaSharesTheStageDuringReply_ThenReturnsToBattle()
        {
            _boot.LoadStage("stage-2", playIntro: true);
            for (int i = 0; i < 2; i++)
            {
                Assert.That(_boot.Cutscene.LeftActorId, Is.EqualTo("wanderer"));
                Assert.That(_boot.Cutscene.RightActorId, Is.EqualTo("eosphoros"));
                _boot.Cutscene.CompleteCurrentLine(_boot.ActiveDialogue.Current);
                _boot.AdvanceOrCompleteCutscene();
            }

            var scene = _boot.Cutscene;
            var backdrop = scene.Backdrop;
            Assert.That(scene.ActiveNodeId, Is.EqualTo("s2_1"));
            Assert.That(scene.RightActorId, Is.EqualTo("boss-morbida"));
            scene.CompleteCurrentLine(_boot.ActiveDialogue.Current);
            _boot.AdvanceOrCompleteCutscene();
            Assert.That(scene.ActiveNodeId, Is.EqualTo("s2_2"));
            _boot.SetPaused(true);
            yield return null;
            Assert.That(scene.GetVisibleText(_boot.ActiveDialogue.Current), Is.Empty);
            _boot.SetPaused(false);
            yield return new WaitForSecondsRealtime(.45f);
            Assert.That(scene.Backdrop, Is.SameAs(backdrop));
            Assert.That(scene.LeftActorId, Is.EqualTo("wanderer"));
            Assert.That(scene.RightActorId, Is.EqualTo("boss-morbida"));

            scene.CompleteCurrentLine(_boot.ActiveDialogue.Current);
            _boot.AdvanceOrCompleteCutscene();
            Assert.That(_boot.ScreenState, Is.EqualTo(AppScreenState.Playing));
            Assert.That(scene.Backdrop, Is.Null);
        }

        private void WinCurrentDuel()
        {
            int rounds = 0;
            while (!_boot.Session.State.IsOver && rounds++ < 20)
            {
                var player = _boot.Session.State.Units.Player;
                var option = _boot.Session.State.Duel.GetOptions()
                    .First(o => o.Prediction.Result == ClashResult.Win);
                var result = _boot.Session.TryExecute(ActionRequest.ClashSkill(player.Id, option.SkillId));
                Assert.That(result.Success, Is.True, result.Message);
            }
            Assert.That(_boot.Session.State.Result, Is.EqualTo(StageResult.Victory));
        }
    }
}
