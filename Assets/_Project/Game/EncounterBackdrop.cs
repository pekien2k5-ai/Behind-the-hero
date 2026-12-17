using System;
using BTH.Content.Dialogues;
using UnityEngine;

namespace BTH.Game
{
    /// <summary>Phông xa, ánh sáng và nền đứng của nhân vật. Không thay đổi texture gốc.</summary>
    internal sealed class EncounterBackdrop : IDisposable
    {
        private DialogueBackdrop _view;
        private Texture2D _floor, _shade, _shadow;
        private bool _fallback;
        public Texture2D Scenery { get; private set; }

        public void Load(DialogueSceneCue scene)
        {
            _view = DialogueDirectionCatalog.Backdrop(scene);
            Scenery = Resources.Load<Texture2D>(_view.Resource);
            _fallback = Scenery == null;
            if (_fallback) Scenery = Resources.Load<Texture2D>(scene.BackgroundResource);

            if (_floor == null) _floor = NewTexture(EncounterFloor.Width, EncounterFloor.Height, FilterMode.Point);
            EncounterFloor.Paint(_floor, scene.Atmosphere, _view.Resource);
            if (_shade == null)
            {
                _shade = NewTexture(128, 48, FilterMode.Bilinear);
                for (int y = 0; y < _shade.height; y++)
                for (int x = 0; x < _shade.width; x++)
                {
                    float u = Mathf.Abs(x / 63.5f - 1f), v = y / 47f;
                    float edge = Mathf.Pow(u, 3f) * .55f + Mathf.Pow(v, 6f) * .25f;
                    float haze = Mathf.SmoothStep(0, .72f, 1 - v * 4.5f);
                    _shade.SetPixel(x, y, new Color(.015f, .022f, .055f, Mathf.Clamp01(edge + haze + .08f)));
                }
                _shade.Apply(false, true);
                _shadow = NewTexture(64, 12, FilterMode.Bilinear);
                for (int y = 0; y < _shadow.height; y++)
                for (int x = 0; x < _shadow.width; x++)
                {
                    float u = (x - 31.5f) / 31f, v = (y - 5.5f) / 5.5f;
                    _shadow.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(1f - u * u - v * v)));
                }
                _shadow.Apply(false, true);
            }
        }

        public void Draw(float ground, float width, float time)
        {
            if (Event.current.type != EventType.Repaint) return;
            const float top = 70f;
            float left = (1280f - width) * .5f;
            var bounds = new Rect(left, top, width, ground - top + 6f);
            var saved = GUI.color;
            if (Scenery != null)
            {
                // Chọn vùng nhìn quanh tâm kiến trúc của mỗi cảnh, không để lọt tầng tranh bên cạnh.
                float band = _fallback ? 1f : .5f;
                float baseY = _fallback || _view.Lower ? 0 : .5f;
                float w = .98f;
                float h = Mathf.Min(band - .01f, w * bounds.height / bounds.width * Scenery.width / Scenery.height);
                float center = baseY + band * (1f - _view.FocusY);
                float y = Mathf.Clamp(center - h * .5f, baseY + .005f, baseY + band - h - .005f);
                float drift = Mathf.Sin(time * .12f) * .004f;
                GUI.color = saved * new Color(.85f, .85f, .88f);
                GUI.DrawTextureWithTexCoords(bounds, Scenery, new Rect(.01f + drift, y, w, h));
                GUI.color = saved;
                GUI.DrawTexture(bounds, _shade);
            }

            float floorWidth = Mathf.Max(width, EncounterFloor.Width * 2f);
            var floor = new Rect(left, ground - EncounterFloor.Pivot * 2, width, EncounterFloor.Height * 2);
            float visible = width / floorWidth;
            GUI.DrawTextureWithTexCoords(floor, _floor, new Rect((1 - visible) * .5f, 0, visible, 1));
            GUI.color = saved * new Color32(13, 14, 23, 255);
            GUI.DrawTexture(new Rect(left, floor.yMax, width, 720 - floor.yMax), Texture2D.whiteTexture);
            GUI.color = saved;
        }

        public void DrawShadow(float x, float ground, float size, bool speaking)
        {
            if (Event.current.type != EventType.Repaint) return;
            var previous = GUI.color;
            float y = ground + size * .074f;
            GUI.color *= new Color(.01f, .008f, .02f, .92f);
            GUI.DrawTexture(new Rect(x - size * .39f, y - 12, size * .78f, 26), _shadow);
            if (speaking)
            {
                GUI.color = previous * new Color(.98f, .76f, .34f, .5f);
                GUI.DrawTexture(new Rect(x - size * .29f, y - 4, size * .58f, 9), _shadow);
            }
            GUI.color = previous;
        }

        private static Texture2D NewTexture(int w, int h, FilterMode filter) =>
            new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = filter, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave
            };

        public void Reset() => Scenery = null;

        public void Dispose()
        {
            foreach (var t in new[] { _floor, _shade, _shadow })
            {
                if (t == null) continue;
                if (Application.isPlaying) UnityEngine.Object.Destroy(t);
                else UnityEngine.Object.DestroyImmediate(t);
            }
            Scenery = _floor = _shade = _shadow = null;
        }
    }
}
