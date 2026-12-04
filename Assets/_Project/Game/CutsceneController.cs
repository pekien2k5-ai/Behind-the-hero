using System;
using System.Collections.Generic;
using BTH.Content.Dialogues;
using BTH.Content.Units;
using BTH.Core.Grid;
using BTH.Core.Run;
using UnityEngine;

namespace BTH.Game
{
    /// <summary>Dàn cảnh theo từng node truyện, sử dụng sprite, nền, đạo cụ và VFX hiện có.</summary>
    public sealed class CutsceneController
    {
        private struct ActorRig
        {
            public DialogueActorCue Cue;
            public float X;
            public float Age;
            public UnitAnimState Animation;
        }

        private const float Width = 1280f;
        private const float Height = 720f;
        private const float CharactersPerSecond = 48f;
        private readonly DialogueBoxView _box = new DialogueBoxView();
        private readonly Dictionary<string, Texture2D> _props = new Dictionary<string, Texture2D>();
        private GUIStyle _actorNameStyle;
        private ActorRig[] _actors = Array.Empty<ActorRig>();
        private string _stageId;
        private bool _isOutro;
        private string _nodeId;
        private DialogueSceneCue _scene;
        private Texture2D _background;
        private float _elapsed, _nodeElapsed, _fadeElapsed;
        private int _revealedChars;
        private bool _lineComplete;

        public bool IsLineComplete => _lineComplete;
        public string ActiveNodeId => _nodeId ?? string.Empty;
        public DialogueSceneCue Scene => _scene;
        public string LeftActorId => _actors.Length > 0 ? _actors[0].Cue.UnitId : string.Empty;
        public string RightActorId => _actors.Length > 1 ? _actors[_actors.Length - 1].Cue.UnitId : string.Empty;
        public UnitAnimState LeftAnimState => _actors.Length > 0 ? _actors[0].Animation : UnitAnimState.Idle;
        public UnitAnimState RightAnimState => _actors.Length > 1 ? _actors[_actors.Length - 1].Animation : UnitAnimState.Idle;

        public void Reset()
        {
            _actors = Array.Empty<ActorRig>();
            _scene = null;
            _background = null;
            _nodeId = null;
            _elapsed = _nodeElapsed = _fadeElapsed = 0f;
            _revealedChars = 0;
            _lineComplete = false;
            _box.Reset();
        }

        public void Begin(string stageId, bool isOutro, DialogueNode initialNode,
            Action<string> playSfx, Action<float, float> triggerShake)
        {
            Reset();
            _stageId = string.IsNullOrEmpty(stageId) ? "stage-1" : stageId;
            _isOutro = isOutro;
            ShowNode(initialNode, playSfx, triggerShake);
        }

        public void ShowNode(DialogueNode node, Action<string> playSfx, Action<float, float> triggerShake)
        {
            if (node == null || string.Equals(_nodeId, node.Id, StringComparison.Ordinal)) return;
            var next = DialogueSceneCatalog.Resolve(_stageId, _isOutro, node.Id);
            bool changeLocation = _scene == null || _scene.BackgroundResource != next.BackgroundResource ||
                                  _scene.Location != next.Location;
            var rigs = new ActorRig[next.Actors.Length];
            for (int i = 0; i < rigs.Length; i++)
            {
                var cue = next.Actors[i];
                float target = cue.CenterX * Width;
                float start = target + (cue.FacingLeft ? 180f : -180f);
                if (!changeLocation)
                    for (int j = 0; j < _actors.Length; j++)
                        if (_actors[j].Cue.UnitId == cue.UnitId) { start = _actors[j].X; break; }
                // Người đã ngã nằm tại vị trí của cảnh, không trượt vào khung hình.
                if (cue.Pose == DialoguePose.Fallen || cue.Pose == DialoguePose.Weary) start = target;
                rigs[i] = new ActorRig { Cue = cue, X = start, Animation = AnimationFor(cue.Pose) };
            }
            _actors = rigs;
            if (_scene == null || _scene.BackgroundResource != next.BackgroundResource)
                _background = Resources.Load<Texture2D>(next.BackgroundResource);
            _scene = next;
            _nodeId = node.Id;
            _nodeElapsed = 0f;
            _revealedChars = 0;
            _lineComplete = string.IsNullOrEmpty(node.Text);
            if (changeLocation) _fadeElapsed = 0f;
            if (!string.IsNullOrEmpty(next.SoundId)) playSfx?.Invoke(next.SoundId);
            if (next.Shake > 0f) triggerShake?.Invoke(next.Shake, 0.28f);
        }

        public void Tick(float unscaledDt, DialogueNode currentNode,
            Action<string> playSfx, Action<float, float> triggerShake)
        {
            if (currentNode == null) return;
            ShowNode(currentNode, playSfx, triggerShake);
            // Giới hạn thời gian mỗi bước nhưng giữ đủ tốc độ khi Game View chạy ở FPS thấp.
            float dt = Mathf.Clamp(unscaledDt, 0f, 0.15f);
            _elapsed += dt;
            _nodeElapsed += dt;
            _fadeElapsed += dt;
            if (!_lineComplete)
            {
                int length = currentNode.Text.Length;
                _revealedChars = Mathf.Min(length, Mathf.FloorToInt(_nodeElapsed * CharactersPerSecond));
                _lineComplete = _revealedChars >= length;
            }
            for (int i = 0; i < _actors.Length; i++)
            {
                var rig = _actors[i];
                rig.Age += dt;
                float target = rig.Cue.CenterX * Width;
                rig.X = Mathf.MoveTowards(rig.X, target, dt * 360f);
                if (rig.Cue.Pose == DialoguePose.Attack)
                    rig.Animation = rig.Age < 0.55f ? UnitAnimState.Attack : UnitAnimState.Idle;
                else if (rig.Cue.Pose == DialoguePose.Fallen)
                    rig.Animation = UnitAnimState.Death;
                else
                    rig.Animation = Mathf.Abs(rig.X - target) > 2f ? UnitAnimState.Walk : UnitAnimState.Idle;
                _actors[i] = rig;
            }
        }

        public void CompleteCurrentLine(DialogueNode node)
        {
            if (node == null) return;
            _revealedChars = node.Text.Length;
            _lineComplete = true;
        }

        public string GetVisibleText(DialogueNode node)
        {
            string text = node?.Text ?? string.Empty;
            return _lineComplete ? text : text.Substring(0, Mathf.Clamp(_revealedChars, 0, text.Length));
        }

        public void HoldScene()
        {
            _fadeElapsed = _nodeElapsed = 1f;
            for (int i = 0; i < _actors.Length; i++)
            {
                var rig = _actors[i];
                rig.X = rig.Cue.CenterX * Width;
                rig.Age = 1f;
                rig.Animation = rig.Cue.Pose == DialoguePose.Fallen ? UnitAnimState.Death : UnitAnimState.Idle;
                _actors[i] = rig;
            }
        }

        public void DrawEndingBackdrop(MenuModalView theme)
        {
            if (_scene != null) DrawScene(474f, DialogueCatalog.Narrator, theme);
        }

        public void Draw(DialogueRunner runner, IRunKnowledge knowledge, MenuModalView theme,
            Action onAdvance, Action<int> onChoose, Action onSkip, Action onPause)
        {
            if (runner == null || runner.IsFinished || _scene == null) return;
            var node = runner.Current;
            Rect box = _box.Measure(node, theme);
            float ground = Mathf.Min(474f, box.y - 20f);
            DrawScene(ground, node.Speaker, theme);
            if (DrawHeader(node, theme, onSkip, onPause)) return;
            _box.Draw(runner, knowledge, theme, ResolveActorName(node.Speaker), GetVisibleText(node),
                _lineComplete, onAdvance, onChoose);
            if (_fadeElapsed < 0.32f)
                Fill(new Rect(0, 0, Width, Height), new Color(0.01f, 0.02f, 0.02f, 1f - _fadeElapsed / 0.32f));
        }

        private void DrawScene(float ground, string speaker, MenuModalView theme)
        {
            var inverse = GUI.matrix.inverse;
            Vector3 start = inverse.MultiplyPoint3x4(Vector3.zero);
            Vector3 end = inverse.MultiplyPoint3x4(new Vector3(Screen.width, Screen.height, 0f));
            Fill(new Rect(start.x, start.y, end.x - start.x, end.y - start.y), new Color(0.02f, 0.03f, 0.03f));
            if (_background != null)
            {
                float pan = Mathf.Sin(_elapsed * 0.12f) * 7f;
                if (_scene.BackgroundResource == "Art/Menu/title_sanctuary")
                {
                    // Lấy phần kiến trúc phía trên, dành sân khấu cho nhân vật của đoạn truyện.
                    GUI.DrawTextureWithTexCoords(new Rect(-16f + pan, -8f, Width + 32f, Height + 16f),
                        _background, new Rect(0.125f, 0.25f, 0.75f, 0.75f));
                }
                else
                {
                    float backgroundHeight = (Width + 32f) * _background.height / _background.width;
                    GUI.DrawTexture(new Rect(-16f + pan, ground + 24f - backgroundHeight,
                        Width + 32f, backgroundHeight), _background, ScaleMode.StretchToFill);
                }
            }
            Fill(new Rect(0, 0, Width, Height), AtmosphereColor(0.24f));
            DrawSetDressing(ground);
            DrawParticles(ground);
            bool narration = speaker == DialogueCatalog.Narrator;
            for (int i = 0; i < _actors.Length; i++)
                DrawActor(_actors[i], ground, narration || speaker == _actors[i].Cue.UnitId,
                    speaker == _actors[i].Cue.UnitId, theme);
            DrawEffect(ground);
        }

        private bool DrawHeader(DialogueNode node, MenuModalView theme, Action onSkip, Action onPause)
        {
            Fill(new Rect(0, 0, Width, 72f), new Color(0.025f, 0.045f, 0.045f, 0.94f));
            theme.Divider(new Rect(24f, 70f, Width - 48f, 1f));
            string chapter = _stageId == "stage-1" ? "HỒI I · LỜI NGUYỀN"
                : _stageId == "stage-5" ? "HỒI III · ÁNH HÀO QUANG VÀ SỰ THẬT" : "HỒI II · HÀNH TRÌNH THẢO PHẠT";
            GUI.Label(new Rect(28f, 9f, 900f, 19f), chapter, theme.Kicker);
            GUI.Label(new Rect(28f, 31f, 900f, 30f), _scene.Location, theme.Heading);
            if (node.Choices.Count == 0 && theme.Button(new Rect(968f, 20f, 138f, 32f), "Bỏ qua đoạn"))
            {
                onSkip?.Invoke();
                return true;
            }
            if (theme.Button(new Rect(1118f, 20f, 134f, 32f), "Tạm dừng [ESC]"))
            {
                onPause?.Invoke();
                return true;
            }
            return false;
        }

        private void DrawSetDressing(float ground)
        {
            // Ghép sàn và đạo cụ từ các tile có sẵn, không ghi lại bất kỳ PNG nào.
            for (int x = 0; x < 14; x++)
                DrawSprite(new Rect(x * 96f - 32f, ground - 5f, 96f, 70f),
                    ArtCatalog.GetTerrainSprite(TerrainId.Floor, _stageId, x, 0), false);
            for (int i = 0; i < _scene.Props.Length; i++)
            {
                string id = _scene.Props[i];
                if (!_props.TryGetValue(id, out var texture))
                {
                    texture = Resources.Load<Texture2D>("Art/Tilesets/" + id);
                    _props[id] = texture;
                }
                if (texture == null) continue;
                float x = 76f + i * 515f;
                float size = id.StartsWith("pillar", StringComparison.Ordinal) ? 112f : 68f;
                GUI.DrawTexture(new Rect(x, ground - size + 6f, size, size), texture, ScaleMode.ScaleToFit);
            }
            Fill(new Rect(0, ground + 32f, Width, Height - ground), new Color(0.025f, 0.04f, 0.04f, 0.55f));
        }

        private void DrawActor(ActorRig rig, float ground, bool focus, bool speaking, MenuModalView theme)
        {
            // Sheet Morbida xen tư thế niệm phép vào cả hàng Idle/Walk.
            // Giữ frame đứng khi chờ và khi đi vào cảnh để tránh nháy giữa hai tư thế.
            bool stillPose = rig.Cue.UnitId == UnitCatalog.PlagueWitchId &&
                (rig.Animation == UnitAnimState.Idle || rig.Animation == UnitAnimState.Walk);
            var frames = ArtCatalog.GetUnitAnimFrames(rig.Cue.UnitId,
                stillPose ? UnitAnimState.Idle : rig.Animation);
            if (frames == null || frames.Length == 0) return;
            int index;
            if (stillPose)
                index = 0;
            else if (rig.Animation == UnitAnimState.Death)
                // Hai frame cuối của sheet là bước tan biến, không giữ được hình nhân vật trong cảnh kể.
                index = Mathf.Min(Mathf.FloorToInt(rig.Age * 7f), Mathf.Min(1, frames.Length - 1));
            else if (rig.Animation == UnitAnimState.Attack)
                index = Mathf.Min(Mathf.FloorToInt(rig.Age * 8f), frames.Length - 1);
            else
                index = Mathf.FloorToInt(_elapsed * (rig.Animation == UnitAnimState.Walk ? 9f : 4.5f)) % frames.Length;
            float size = 216f * rig.Cue.Scale;
            bool weary = rig.Cue.Pose == DialoguePose.Weary;
            float height = size * (weary ? 0.84f : 1f);
            float bob = rig.Cue.Pose == DialoguePose.Fallen || weary ? 0f : Mathf.Sin(_elapsed * 2.2f) * 2f;
            // Pivot sprite nằm ở 15% chiều cao tính từ đáy canvas.
            Rect rect = new Rect(rig.X - size * 0.5f, ground - height * 0.85f + bob, size, height);
            Fill(new Rect(rig.X - size * 0.23f, ground - 4f, size * 0.46f, 9f),
                speaking ? new Color(0.76f, 0.64f, 0.34f, 0.47f) : new Color(0f, 0f, 0f, 0.42f));
            Color previous = GUI.color;
            if (!focus) GUI.color *= new Color(0.68f, 0.71f, 0.71f, 1f);
            DrawSprite(rect, frames[index], rig.Cue.FacingLeft);
            GUI.color = previous;
            if (speaking)
                DrawActorName(rig.X, rect.y, ResolveActorName(rig.Cue.UnitId), theme);
        }

        private void DrawActorName(float centerX, float headY, string name, MenuModalView theme)
        {
            if (_actorNameStyle == null)
            {
                _actorNameStyle = new GUIStyle(theme.Body)
                {
                    fontSize = 16,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    wordWrap = false,
                    padding = new RectOffset()
                };
                _actorNameStyle.normal.textColor = new Color(0.92f, 0.84f, 0.63f);
            }
            var content = new GUIContent(name);
            float width = Mathf.Ceil(Mathf.Clamp(_actorNameStyle.CalcSize(content).x + 36f, 136f, 280f));
            float x = Mathf.Round(Mathf.Clamp(centerX - width * 0.5f, 24f, Width - width - 24f));
            float y = Mathf.Round(Mathf.Max(78f, headY - 44f));
            Rect tag = new Rect(x, y, width, 38f);
            theme.Card(tag);
            GUI.Label(new Rect(tag.x + 12f, tag.y + 5f, tag.width - 24f, tag.height - 10f),
                content, _actorNameStyle);
        }

        private void DrawEffect(float ground)
        {
            if (string.IsNullOrEmpty(_scene.VfxId) || _nodeElapsed >= 0.85f) return;
            var frames = ArtCatalog.GetVfxFrames(_scene.VfxId);
            if (frames == null || frames.Length == 0) return;
            float x = Width * 0.5f;
            for (int i = 0; i < _actors.Length; i++)
                if (_actors[i].Cue.UnitId == _scene.VfxTargetId) { x = _actors[i].X; break; }
            int frame = Mathf.Min(Mathf.FloorToInt(_nodeElapsed / 0.85f * frames.Length), frames.Length - 1);
            DrawSprite(new Rect(x - 130f, ground - 228f, 260f, 260f), frames[frame], false);
        }

        private void DrawParticles(float ground)
        {
            Color tint = AtmosphereColor(0.42f);
            for (int i = 0; i < 14; i++)
            {
                float x = Mathf.Repeat(i * 97f + _elapsed * (8f + i % 3 * 3f), Width);
                float y = 92f + Mathf.Repeat(i * 41f - _elapsed * 9f, Mathf.Max(1f, ground - 110f));
                Fill(new Rect(x, y, 2f + i % 2, 2f + i % 2), tint);
            }
        }

        private Color AtmosphereColor(float alpha)
        {
            switch (_scene.Atmosphere)
            {
                case DialogueAtmosphere.Holy: return new Color(0.76f, 0.62f, 0.28f, alpha);
                case DialogueAtmosphere.Poison: return new Color(0.20f, 0.37f, 0.20f, alpha);
                case DialogueAtmosphere.Void: return new Color(0.31f, 0.20f, 0.48f, alpha);
                case DialogueAtmosphere.Fire: return new Color(0.52f, 0.23f, 0.10f, alpha);
                case DialogueAtmosphere.Dawn: return new Color(0.22f, 0.29f, 0.30f, alpha);
                case DialogueAtmosphere.Ash: return new Color(0.28f, 0.23f, 0.20f, alpha);
                default: return new Color(0.055f, 0.07f, 0.10f, alpha + 0.08f);
            }
        }

        private static UnitAnimState AnimationFor(DialoguePose pose)
        {
            switch (pose)
            {
                case DialoguePose.Attack: return UnitAnimState.Attack;
                case DialoguePose.Fallen: return UnitAnimState.Death;
                case DialoguePose.Walk: return UnitAnimState.Walk;
                default: return UnitAnimState.Idle;
            }
        }

        private static void Fill(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color *= color;
            GUI.DrawTexture(rect, ArtCatalog.WhiteTex);
            GUI.color = previous;
        }

        private static void DrawSprite(Rect rect, Sprite sprite, bool flip)
        {
            if (sprite == null) return;
            Rect part = sprite.textureRect;
            var texture = sprite.texture;
            Rect uv = new Rect(part.x / texture.width, part.y / texture.height,
                part.width / texture.width, part.height / texture.height);
            if (flip) uv = new Rect(uv.x + uv.width, uv.y, -uv.width, uv.height);
            GUI.DrawTextureWithTexCoords(rect, texture, uv);
        }

        private static string ResolveActorName(string id)
        {
            switch (id)
            {
                case DialogueCatalog.Narrator: return "Người dẫn chuyện";
                case UnitCatalog.WandererId: return "Kẻ Lang Thang";
                case UnitCatalog.EosphorosId: return "Dũng Giả Eosphoros";
                case UnitCatalog.AshenExecutionerId: return "Đao Phủ Tro Tàn";
                case UnitCatalog.PlagueWitchId: return "Vu Nữ Morbida";
                case UnitCatalog.AbyssKnightId: return "Kỵ Sĩ Hư Không";
                case UnitCatalog.DemonKingMalkorId: return "Quỷ Vương Malkor";
                case UnitCatalog.FallenEosphorosId: return "Eosphoros Sa Ngã";
                default: return id;
            }
        }
    }
}
