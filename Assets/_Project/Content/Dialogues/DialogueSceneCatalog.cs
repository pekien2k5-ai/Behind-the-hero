using BTH.Content.Units;

namespace BTH.Content.Dialogues
{
    public enum DialoguePose { Idle, Walk, Attack, Weary, Fallen }
    public enum DialogueAtmosphere { Ash, Shadow, Holy, Poison, Void, Fire, Dawn }

    public readonly struct DialogueActorCue
    {
        public DialogueActorCue(string unitId, float centerX, DialoguePose pose = DialoguePose.Idle,
            bool facingLeft = false, float scale = 1f)
        {
            UnitId = unitId;
            CenterX = centerX;
            Pose = pose;
            FacingLeft = facingLeft;
            Scale = scale;
        }

        public string UnitId { get; }
        public float CenterX { get; }
        public DialoguePose Pose { get; }
        public bool FacingLeft { get; }
        public float Scale { get; }
    }

    /// <summary>Chỉ dẫn dàn cảnh, dùng tài nguyên có sẵn. Tọa độ nhân vật nằm trong khoảng 0–1.</summary>
    public sealed class DialogueSceneCue
    {
        public string BackgroundResource { get; set; }
        public string Location { get; set; }
        public DialogueAtmosphere Atmosphere { get; set; }
        public DialogueActorCue[] Actors { get; set; }
        public string[] Props { get; set; } = System.Array.Empty<string>();
        public string VfxId { get; set; }
        public string VfxTargetId { get; set; }
        public string SoundId { get; set; }
        public float Shake { get; set; }
    }

    public static class DialogueSceneCatalog
    {
        private const string Wanderer = UnitCatalog.WandererId;
        private const string Eosphoros = UnitCatalog.EosphorosId;
        private const string Fallen = UnitCatalog.FallenEosphorosId;
        private const string Malkor = UnitCatalog.DemonKingMalkorId;

        public static DialogueSceneCue Resolve(string stageId, bool isOutro, string nodeId)
        {
            nodeId = nodeId ?? string.Empty;
            switch (stageId)
            {
                case "stage-2": return Stage2(nodeId, isOutro);
                case "stage-3": return Stage3(nodeId, isOutro);
                case "stage-4": return Stage4(nodeId, isOutro);
                case "stage-5": return Stage5(nodeId, isOutro);
                default: return Stage1(nodeId, isOutro);
            }
        }

        private static DialogueActorCue Actor(string id, float x, DialoguePose pose = DialoguePose.Idle,
            bool facingLeft = false, float scale = 1f) => new DialogueActorCue(id, x, pose, facingLeft, scale);

        private static DialogueSceneCue Scene(string background, string location, DialogueAtmosphere atmosphere,
            params DialogueActorCue[] actors) => new DialogueSceneCue
        {
            BackgroundResource = background,
            Location = location,
            Atmosphere = atmosphere,
            Actors = actors
        };

        private static DialogueSceneCue Effect(DialogueSceneCue scene, string vfx, string target, string sound, float shake = 0f)
        {
            scene.VfxId = vfx;
            scene.VfxTargetId = target;
            scene.SoundId = sound;
            scene.Shake = shake;
            return scene;
        }

        private static DialogueSceneCue Oakhaven(params DialogueActorCue[] actors)
        {
            var scene = Scene("Art/Backgrounds/bg_oakhaven_ruins", "Oakhaven · Tàn tích sau cuộc càn quét",
                DialogueAtmosphere.Ash, actors);
            scene.Props = new[] { "rubble_rocks", "pillar_broken", "torch_unlit" };
            return scene;
        }

        private static DialogueSceneCue Refuge(params DialogueActorCue[] actors)
        {
            var scene = Scene("Art/Backgrounds/bg_oakhaven_ruins", "Ven kinh đô · Nơi trú chân của người lưu lạc",
                DialogueAtmosphere.Shadow, actors);
            scene.Props = new[] { "wall_cracked", "rubble_rocks", "torch_unlit" };
            return scene;
        }

        private static DialogueSceneCue Sanctuary(params DialogueActorCue[] actors)
        {
            var scene = Scene("Art/Menu/title_sanctuary", "Thánh điện · Ánh hào quang của Dũng Giả",
                DialogueAtmosphere.Holy, actors);
            scene.Props = new[] { "pillar_intact", "stairs_up", "pillar_intact" };
            return scene;
        }

        private static DialogueSceneCue Chamber(params DialogueActorCue[] actors)
        {
            var scene = Scene("Art/Backgrounds/bg_mausoleum", "Dưới thánh điện · Mật thất không người chứng kiến",
                DialogueAtmosphere.Shadow, actors);
            scene.Props = new[] { "pillar_intact", "torch_lit", "pillar_intact" };
            return scene;
        }

        private static DialogueSceneCue Stage1(string id, bool outro)
        {
            if (outro)
                return Oakhaven(Actor(Wanderer, 0.32f), Actor(Eosphoros, 0.68f, facingLeft: true));

            switch (id)
            {
                case "s1_story_1":
                case "s1_story_2":
                    return Oakhaven(Actor(Wanderer, 0.43f, DialoguePose.Walk));
                case "s1_story_3":
                    return Effect(Oakhaven(Actor(Wanderer, 0.43f, DialoguePose.Weary)),
                        "rewind", Wanderer, "transform_dark");
                case "s1_story_4":
                    return Refuge(Actor(Wanderer, 0.35f, DialoguePose.Weary));
                case "s1_story_5":
                    return Effect(Refuge(Actor(Wanderer, 0.35f, DialoguePose.Weary),
                        Actor(Eosphoros, 0.65f, facingLeft: true)), "divine-barrier", Eosphoros, "transform_light");
                case "s1_story_6":
                    return Effect(Refuge(Actor(Wanderer, 0.38f), Actor(Eosphoros, 0.61f, facingLeft: true)),
                        "holy-pillar", Wanderer, "checkpoint");
                case "s1_1":
                case "s1_1b":
                case "s1_1c":
                    return Refuge(Actor(Wanderer, 0.36f), Actor(Eosphoros, 0.64f, facingLeft: true));
                case "s1_3":
                    return Effect(Oakhaven(Actor(Wanderer, 0.28f),
                        Actor(UnitCatalog.AshenExecutionerId, 0.72f, DialoguePose.Attack, true)),
                        "earth-crack", UnitCatalog.AshenExecutionerId, "boss_roar", 0.18f);
                default:
                    return Oakhaven(Actor(Wanderer, 0.28f), Actor(UnitCatalog.AshenExecutionerId, 0.72f, facingLeft: true));
            }
        }

        private static DialogueSceneCue Stage2(string id, bool outro)
        {
            const string background = "Art/Backgrounds/bg_catacomb_toxic";
            const string location = "Hầm Mộ Độc Khí · Lối đi qua vùng bệnh dịch";
            if (outro || id == "s2_story_1" || id == "s2_story_2")
                return Scene(background, location, DialogueAtmosphere.Poison,
                    Actor(Wanderer, 0.32f), Actor(Eosphoros, 0.68f, DialoguePose.Weary, true));

            var scene = Scene(background, location, DialogueAtmosphere.Poison,
                Actor(Wanderer, 0.28f), Actor(UnitCatalog.PlagueWitchId, 0.72f, facingLeft: true));
            scene.Props = new[] { "pillar_broken", "poison_puddle", "wall_moss" };
            return id == "s2_1" ? Effect(scene, "plague-storm", UnitCatalog.PlagueWitchId, "boss_attack") : scene;
        }

        private static DialogueSceneCue Stage3(string id, bool outro)
        {
            const string background = "Art/Backgrounds/bg_void_arena";
            const string location = "Hành Lang Hư Không · Cổng thành bên vực sâu";
            if (outro || id.StartsWith("s3_story", System.StringComparison.Ordinal))
            {
                var scene = Scene(background, location, DialogueAtmosphere.Void,
                    Actor(Wanderer, 0.32f), Actor(Eosphoros, id == "s3_end_3" ? 0.76f : 0.67f,
                        DialoguePose.Weary, id != "s3_end_3"));
                scene.Props = new[] { "pillar_broken", "pillar_intact", "rubble_rocks" };
                if (id == "s3_story_1")
                    return Effect(scene, "rewind", Wanderer, "transform_dark");
                return scene;
            }

            var encounter = Scene(background, location, DialogueAtmosphere.Void,
                Actor(Wanderer, 0.28f), Actor(UnitCatalog.AbyssKnightId, 0.72f, facingLeft: true));
            return id == "s3_1" ? Effect(encounter, "void-spear-beam", UnitCatalog.AbyssKnightId, "boss_attack") : encounter;
        }

        private static DialogueSceneCue Stage4(string id, bool outro)
        {
            var scene = Scene("Art/Backgrounds/bg_fire_arena", "Vương tọa Hỏa Ngục · Trận chiến với Malkor",
                DialogueAtmosphere.Fire,
                Actor(Wanderer, 0.43f, outro ? DialoguePose.Attack : DialoguePose.Idle),
                Actor(Eosphoros, 0.18f, DialoguePose.Weary),
                Actor(Malkor, 0.77f, outro ? DialoguePose.Fallen : DialoguePose.Idle, true, 1.22f));
            scene.Props = new[] { "torch_lit", "rubble_rocks", "torch_lit" };
            if (outro) return Effect(scene, "swift-slash", Malkor, "attack3", 0.12f);
            if (id == "s4_1")
            {
                scene.Actors[2] = Actor(Malkor, 0.77f, DialoguePose.Attack, true, 1.22f);
                return Effect(scene, "hellfire-greatsword", Malkor, "boss_roar", 0.22f);
            }
            return scene;
        }

        private static DialogueSceneCue Stage5(string id, bool outro)
        {
            if (!outro)
            {
                if (id == "s5_story_1" || id == "s5_story_2")
                    return Sanctuary(Actor(Eosphoros, 0.59f),
                        Actor(Wanderer, 0.25f, DialoguePose.Weary));
                if (id == "s5_story_3")
                    return Chamber(Actor(Wanderer, 0.34f), Actor(Fallen, 0.69f, facingLeft: true));
                var intro = Chamber(Actor(Wanderer, 0.31f), Actor(Fallen, 0.70f, facingLeft: true));
                if (id == "s5_2b" || id == "s5_4")
                    return Effect(intro, "dark-pillar", Fallen, "transform_dark", 0.10f);
                return intro;
            }

            switch (id)
            {
                case "ending_a_1":
                    return Effect(Chamber(Actor(Wanderer, 0.43f, DialoguePose.Weary),
                        Actor(Fallen, 0.60f, DialoguePose.Attack, true)),
                        "holy-light-slash", Wanderer, "boss_attack", 0.16f);
                case "ending_a_2":
                    return Chamber(Actor(Wanderer, 0.39f, DialoguePose.Fallen),
                        Actor(Fallen, 0.68f, facingLeft: true));
                case "ending_a_3":
                    return Sanctuary(Actor(Eosphoros, 0.67f, DialoguePose.Walk));
                case "ending_b_1":
                    return Effect(Chamber(Actor(Wanderer, 0.43f, DialoguePose.Attack),
                        Actor(Fallen, 0.61f, DialoguePose.Attack, true)),
                        "swift-slash", Fallen, "attack3", 0.16f);
                case "ending_b_2":
                    return Chamber(Actor(Wanderer, 0.39f), Actor(Fallen, 0.68f, DialoguePose.Fallen, true));
                case "ending_b_3":
                    return Chamber(Actor(Wanderer, 0.29f, DialoguePose.Walk, true),
                        Actor(Fallen, 0.74f, DialoguePose.Fallen, true));
                case "ending_b_monologue_1":
                case "ending_b_monologue_2":
                    var epilogue = Scene("Art/Menu/title_sanctuary", "Ngoài kinh đô · Kẻ lữ hành rời ánh hào quang",
                        DialogueAtmosphere.Dawn, Actor(Wanderer, id == "ending_b_monologue_2" ? 0.23f : 0.43f,
                            DialoguePose.Walk, true));
                    return epilogue;
                default:
                    // Chiến thắng trận đấu mở ra quyết định cuối cùng. Eosphoros vẫn còn sống ở thời điểm lựa chọn.
                    return Chamber(Actor(Wanderer, 0.33f), Actor(Fallen, 0.69f, DialoguePose.Weary, true));
            }
        }
    }
}
