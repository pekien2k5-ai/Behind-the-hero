using System;
using System.Collections.Generic;
using BTH.Content.Dialogues;
using BTH.Content.Units;
using BTH.Core.Grid;
using BTH.Core.Run;
using UnityEngine;

namespace BTH.Game
{
    public struct CutsceneActorSnapshot
    {
        public DialogueActorCue Cue;
        public float X;
        public float Age;
        public UnitAnimState Animation;
    }

    /// <summary>Quản lý trạng thái dàn cảnh, nhịp chạy chữ và hoạt ảnh cho từng node truyện.</summary>
    public sealed class CutsceneController
    {
        private const float Width = 1280f;
        private const float CharactersPerSecond = 48f;
        private readonly Dictionary<string, Texture2D> _props = new Dictionary<string, Texture2D>();
        private readonly List<Texture2D> _ownedPropTextures = new List<Texture2D>();
        private CutsceneActorSnapshot[] _actors = Array.Empty<CutsceneActorSnapshot>();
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
        public string StageId => _stageId ?? "stage-1";
        public float Elapsed => _elapsed;
        public float NodeElapsed => _nodeElapsed;
        public float FadeElapsed => _fadeElapsed;
        public Texture2D BackgroundTexture => _background;
        public DialogueSceneCue Scene => _scene;
        public int ActorCount => _actors.Length;
        public string LeftActorId => _actors.Length > 0 ? _actors[0].Cue.UnitId : string.Empty;
        public string RightActorId => _actors.Length > 1 ? _actors[_actors.Length - 1].Cue.UnitId : string.Empty;
        public UnitAnimState LeftAnimState => _actors.Length > 0 ? _actors[0].Animation : UnitAnimState.Idle;
        public UnitAnimState RightAnimState => _actors.Length > 1 ? _actors[_actors.Length - 1].Animation : UnitAnimState.Idle;

        public CutsceneActorSnapshot GetActorSnapshot(int index) => _actors[index];

        public Texture2D GetPropTexture(string propId)
        {
            if (string.IsNullOrEmpty(propId)) return null;
            if (!_props.TryGetValue(propId, out var texture))
            {
                var raw = Resources.Load<Texture2D>("Art/Tilesets/" + propId);
                texture = BuildBlendedPropTexture(raw);
                _props[propId] = texture;
            }
            return texture;
        }

        public void Release()
        {
            for (int i = 0; i < _ownedPropTextures.Count; i++)
            {
                if (_ownedPropTextures[i] != null) UnityEngine.Object.Destroy(_ownedPropTextures[i]);
            }
            _ownedPropTextures.Clear();
            _props.Clear();
        }

        private Texture2D BuildBlendedPropTexture(Texture2D raw)
        {
            if (raw == null || !raw.isReadable) return raw;
            int w = raw.width;
            int h = raw.height;
            if (w < 4 || h < 4) return raw;

            Color32[] src = raw.GetPixels32();
            Color32 c00 = src[0];
            Color32 c10 = src[w - 1];
            Color32 c01 = src[(h - 1) * w];
            Color32 c11 = src[h * w - 1];
            if (c00.a < 240 && c10.a < 240 && c01.a < 240 && c11.a < 240) return raw;

            bool darkUniformCorners = IsDarkUniformCorners(c00, c10, c01, c11, out int avgR, out int avgG, out int avgB);
            Color32[] dst = (Color32[])src.Clone();

            if (darkUniformCorners)
            {
                ClearFloodBackground(dst, w, h, avgR, avgG, avgB);
            }
            else
            {
                ApplyEdgeFeather(dst, w, h, 6);
            }

            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            tex.SetPixels32(dst);
            tex.Apply();
            _ownedPropTextures.Add(tex);
            return tex;
        }

        private static bool IsDarkUniformCorners(Color32 a, Color32 b, Color32 c, Color32 d, out int avgR, out int avgG, out int avgB)
        {
            avgR = (a.r + b.r + c.r + d.r) / 4;
            avgG = (a.g + b.g + c.g + d.g) / 4;
            avgB = (a.b + b.b + c.b + d.b) / 4;
            if (avgR >= 48 || avgG >= 48 || avgB >= 48) return false;
            return MaxDiff(a, avgR, avgG, avgB) < 20 &&
                   MaxDiff(b, avgR, avgG, avgB) < 20 &&
                   MaxDiff(c, avgR, avgG, avgB) < 20 &&
                   MaxDiff(d, avgR, avgG, avgB) < 20;
        }

        private static int MaxDiff(Color32 c, int r, int g, int b) =>
            Mathf.Max(Mathf.Abs(c.r - r), Mathf.Max(Mathf.Abs(c.g - g), Mathf.Abs(c.b - b)));

        private static void ClearFloodBackground(Color32[] pixels, int w, int h, int bgR, int bgG, int bgB)
        {
            bool[] visited = new bool[w * h];
            var queue = new Queue<int>(w * 2 + h * 2);

            void TryEnqueue(int idx)
            {
                if (visited[idx]) return;
                Color32 p = pixels[idx];
                int diff = Mathf.Abs(p.r - bgR) + Mathf.Abs(p.g - bgG) + Mathf.Abs(p.b - bgB);
                if (diff <= 42)
                {
                    visited[idx] = true;
                    queue.Enqueue(idx);
                }
            }

            for (int x = 0; x < w; x++) { TryEnqueue(x); TryEnqueue((h - 1) * w + x); }
            for (int y = 0; y < h; y++) { TryEnqueue(y * w); TryEnqueue(y * w + (w - 1)); }

            while (queue.Count > 0)
            {
                int idx = queue.Dequeue();
                pixels[idx].a = 0;
                int x = idx % w;
                int y = idx / w;
                if (x > 0) TryEnqueue(idx - 1);
                if (x + 1 < w) TryEnqueue(idx + 1);
                if (y > 0) TryEnqueue(idx - w);
                if (y + 1 < h) TryEnqueue(idx + w);
            }

            // Soften 1-pixel fringe around cleared background.
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int idx = y * w + x;
                    if (pixels[idx].a == 0) continue;
                    bool adjCleared = (x > 0 && pixels[idx - 1].a == 0) || (x + 1 < w && pixels[idx + 1].a == 0) ||
                                      (y > 0 && pixels[idx - w].a == 0) || (y + 1 < h && pixels[idx + w].a == 0);
                    if (adjCleared && pixels[idx].r + pixels[idx].g + pixels[idx].b < 110)
                    {
                        pixels[idx].a = 110;
                    }
                }
            }
        }

        private static void ApplyEdgeFeather(Color32[] pixels, int w, int h, int margin)
        {
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int edge = Mathf.Min(Mathf.Min(x, w - 1 - x), Mathf.Min(y, h - 1 - y));
                    if (edge >= margin) continue;
                    float t = edge / (float)margin;
                    int idx = y * w + x;
                    pixels[idx].a = (byte)Mathf.RoundToInt(pixels[idx].a * t * t);
                }
            }
        }

        public Color GetAtmosphereColor(float alpha)
        {
            if (_scene == null) return new Color(0.055f, 0.07f, 0.10f, alpha + 0.08f);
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

        public void Reset()
        {
            _actors = Array.Empty<CutsceneActorSnapshot>();
            _scene = null;
            _background = null;
            _nodeId = null;
            _elapsed = _nodeElapsed = _fadeElapsed = 0f;
            _revealedChars = 0;
            _lineComplete = false;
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
            var rigs = new CutsceneActorSnapshot[next.Actors.Length];
            for (int i = 0; i < rigs.Length; i++)
            {
                var cue = next.Actors[i];
                float target = cue.CenterX * Width;
                float start = target + (cue.FacingLeft ? 180f : -180f);
                if (!changeLocation)
                {
                    for (int j = 0; j < _actors.Length; j++)
                    {
                        if (_actors[j].Cue.UnitId == cue.UnitId)
                        {
                            start = _actors[j].X;
                            break;
                        }
                    }
                }
                // Người đã ngã nằm tại vị trí của cảnh, không trượt vào khung hình.
                if (cue.Pose == DialoguePose.Fallen || cue.Pose == DialoguePose.Weary) start = target;
                rigs[i] = new CutsceneActorSnapshot { Cue = cue, X = start, Animation = AnimationFor(cue.Pose) };
            }
            _actors = rigs;
            if (_scene == null || _scene.BackgroundResource != next.BackgroundResource)
            {
                _background = Resources.Load<Texture2D>(next.BackgroundResource);
            }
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

        public static string ResolveActorName(string id)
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
