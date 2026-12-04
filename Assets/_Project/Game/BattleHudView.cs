using System.Collections.Generic;
using UnityEngine;

namespace BTH.Game
{
    /// <summary>Bố cục, kiểu chữ và các thành phần HUD chiến đấu trong không gian 1280×720.</summary>
    public sealed class BattleHudView
    {
        public static readonly Rect PlayerPanel = new Rect(12f, 12f, 276f, 192f);
        public static readonly Rect CommandsPanel = new Rect(12f, 214f, 276f, 292f);
        public static readonly Rect InfoPanel = new Rect(12f, 516f, 276f, 192f);
        public static readonly Rect HeaderPanel = new Rect(300f, 12f, 968f, 100f);
        public static readonly Rect BoardRect = new Rect(300f, 124f, 968f, 492f);
        public static readonly Rect LogPanel = new Rect(300f, 628f, 968f, 80f);
        public static readonly Color Gold = new Color(0.80f, 0.69f, 0.43f);
        public static readonly Color PlayerHealth = new Color(0.28f, 0.45f, 0.33f);
        public static readonly Color BossHealth = new Color(0.69f, 0.25f, 0.23f);

        private readonly MenuModalView _theme;
        private readonly List<Texture2D> _badgeTextures = new List<Texture2D>();
        private GUIStyle _body, _small, _heading, _title, _bold, _muted, _key;
        private GUIStyle _button, _active, _command, _selectedCommand;
        private GUIStyle _panelStyle;

        public BattleHudView(MenuModalView theme) { _theme = theme; }
        public GUIStyle Body { get { Ensure(); return _body; } }
        public GUIStyle Small { get { Ensure(); return _small; } }
        public GUIStyle Heading { get { Ensure(); return _heading; } }
        public GUIStyle Title { get { Ensure(); return _title; } }
        public GUIStyle Bold { get { Ensure(); return _bold; } }
        public GUIStyle Muted { get { Ensure(); return _muted; } }
        public GUIStyle ButtonStyle { get { Ensure(); return _button; } }
        public GUIStyle ActiveButtonStyle { get { Ensure(); return _active; } }
        public GUIStyle PanelStyle { get { Ensure(); return _panelStyle; } }

        public static float Scale(float width, float height) => Mathf.Min(width / 1280f, height / 720f);

        // Các phép đổi tọa độ dùng chung cho camera, nhãn trên bản đồ và hit-test chuột.
        public static Vector2 ScreenToUi(Vector2 topLeftPoint, float width, float height)
        {
            float scale = Scale(width, height);
            return new Vector2((topLeftPoint.x - (width - 1280f * scale) * 0.5f) / scale,
                (topLeftPoint.y - (height - 720f * scale) * 0.5f) / scale);
        }

        public static Rect CameraViewport(float width, float height)
        {
            float scale = Scale(width, height);
            float originX = (width - 1280f * scale) * 0.5f;
            float originY = (height - 720f * scale) * 0.5f;
            return new Rect((originX + BoardRect.x * scale) / width,
                (height - originY - BoardRect.yMax * scale) / height,
                BoardRect.width * scale / width, BoardRect.height * scale / height);
        }

        public void Backing(bool boardVisible)
        {
            var topLeft = ScreenToUi(Vector2.zero, Screen.width, Screen.height);
            var bottomRight = ScreenToUi(new Vector2(Screen.width, Screen.height), Screen.width, Screen.height);
            var color = new Color(0.025f, 0.045f, 0.045f);
            if (!boardVisible)
            {
                Fill(new Rect(topLeft.x, topLeft.y, bottomRight.x - topLeft.x, bottomRight.y - topLeft.y), color);
                return;
            }
            Fill(new Rect(topLeft.x, topLeft.y, bottomRight.x - topLeft.x, BoardRect.y - topLeft.y), color);
            Fill(new Rect(topLeft.x, BoardRect.yMax, bottomRight.x - topLeft.x, bottomRight.y - BoardRect.yMax), color);
            Fill(new Rect(topLeft.x, BoardRect.y, BoardRect.x - topLeft.x, BoardRect.height), color);
            Fill(new Rect(BoardRect.xMax, BoardRect.y, bottomRight.x - BoardRect.xMax, BoardRect.height), color);
            // Dấu góc mảnh để phân biệt vùng thế giới với các bảng HUD.
            var edge = new Color(0.57f, 0.51f, 0.34f, 0.45f);
            foreach (float x in new[] { BoardRect.x, BoardRect.xMax - 24f })
                foreach (float y in new[] { BoardRect.y - 2f, BoardRect.yMax + 1f }) Fill(new Rect(x, y, 24f, 1f), edge);
        }

        public void Panel(Rect rect) => GUI.Box(rect, GUIContent.none, PanelStyle);
        public void Card(Rect rect) => _theme.Card(rect);
        public void Rule(Rect rect) => _theme.Divider(rect);

        public bool Button(Rect rect, string text, bool active = false)
        {
            Ensure();
            return GUI.Button(rect, text, active ? _active : _button);
        }

        public bool Command(Rect rect, string text, string key, bool selected, string note = "")
        {
            Ensure();
            bool clicked = GUI.Button(rect, GUIContent.none, selected ? _selectedCommand : _command);
            GUI.Label(new Rect(rect.x + 13f, rect.y, rect.width - 83f, rect.height - 1f), text, _bold);
            GUI.Label(new Rect(rect.xMax - 72f, rect.y, 59f, rect.height - 1f),
                string.IsNullOrEmpty(note) ? key : note + " · " + key, _key);
            return clicked;
        }

        public void Portrait(Rect rect, Texture2D portrait)
        {
            Card(rect);
            GUI.DrawTexture(new Rect(rect.x + 4f, rect.y + 4f, rect.width - 8f, rect.height - 8f), portrait, ScaleMode.ScaleToFit);
        }

        public void Meter(Rect rect, int current, int maximum, Color color, float threshold = -1f)
        {
            Fill(rect, new Color(0.45f, 0.42f, 0.29f));
            Fill(new Rect(rect.x + 1f, rect.y + 1f, rect.width - 2f, rect.height - 2f), new Color(0.065f, 0.075f, 0.075f));
            float fillWidth = (rect.width - 4f) * Mathf.Clamp01(current / (float)Mathf.Max(1, maximum));
            if (fillWidth > 0f)
            {
                Fill(new Rect(rect.x + 2f, rect.y + 2f, fillWidth, rect.height - 4f), color);
                Fill(new Rect(rect.x + 2f, rect.y + 2f, fillWidth, 1f), new Color(1f, 0.94f, 0.78f, 0.20f));
            }
            if (threshold >= 0f)
                Fill(new Rect(rect.x + rect.width * threshold, rect.y - 2f, 2f, rect.height + 4f), Gold);
        }

        public void ActionPoints(Rect rect, int current, int maximum)
        {
            GUI.Label(new Rect(rect.x, rect.y, 90f, rect.height), $"AP  {current} / {maximum}", Bold);
            for (int i = 0; i < maximum; i++)
            {
                float x = rect.xMax - (maximum - i) * 19f;
                Fill(new Rect(x, rect.y + 7f, 12f, 7f), i < current ? Gold : new Color(0.15f, 0.20f, 0.18f));
            }
        }

        public void Tag(Rect rect, string text, Color accent)
        {
            Fill(rect, new Color(accent.r, accent.g, accent.b, 0.8f));
            Fill(new Rect(rect.x + 1f, rect.y + 1f, rect.width - 2f, rect.height - 2f), new Color(0.055f, 0.085f, 0.08f, 0.96f));
            GUI.Label(rect, text, KeyCentered());
        }

        private GUIStyle _tag;
        private GUIStyle KeyCentered()
        {
            Ensure();
            if (_tag == null) _tag = new GUIStyle(_small) { alignment = TextAnchor.MiddleCenter, fontSize = 10 };
            return _tag;
        }

        public GUIStyle Badge(Color color)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            texture.SetPixels(new[] { color, color, color, color });
            texture.Apply();
            _badgeTextures.Add(texture);
            var style = new GUIStyle(Bold) { alignment = TextAnchor.MiddleCenter, fontSize = 12 };
            style.normal.background = texture;
            style.normal.textColor = new Color(0.96f, 0.94f, 0.84f);
            return style;
        }

        private void Ensure()
        {
            if (_body != null) return;
            _body = new GUIStyle(_theme.Body) { fontSize = 13, clipping = TextClipping.Clip };
            _small = new GUIStyle(_theme.Small) { fontSize = 11, wordWrap = false };
            _heading = new GUIStyle(_theme.Heading) { fontSize = 16, wordWrap = false };
            _title = new GUIStyle(_theme.TitleStyle) { fontSize = 20 };
            _bold = new GUIStyle(_body) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, wordWrap = false };
            _muted = new GUIStyle(_body);
            _muted.normal.textColor = new Color(0.58f, 0.65f, 0.61f);
            _key = new GUIStyle(_small) { alignment = TextAnchor.MiddleRight, fontSize = 10 };
            _key.normal.textColor = new Color(0.74f, 0.68f, 0.50f);
            _button = new GUIStyle(_theme.ButtonStyle) { fontSize = 12 };
            _active = new GUIStyle(_theme.PrimaryButtonStyle) { fontSize = 12 };
            _command = new GUIStyle(_button);
            _selectedCommand = new GUIStyle(_active);
            var panelTexture = new Texture2D(128, 128, TextureFormat.RGBA32, false)
            { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            panelTexture.SetPixels32(MenuFrameArt.HudPanelPixels(128, 128));
            panelTexture.Apply();
            _badgeTextures.Add(panelTexture);
            _panelStyle = new GUIStyle(_theme.PanelStyle);
            foreach (var state in new[] { _panelStyle.normal, _panelStyle.hover, _panelStyle.active, _panelStyle.focused,
                _panelStyle.onNormal, _panelStyle.onHover, _panelStyle.onActive, _panelStyle.onFocused })
            { state.background = panelTexture; state.scaledBackgrounds = System.Array.Empty<Texture2D>(); }
        }

        public static void Fill(Rect rect, Color color)
        {
            if (rect.width <= 0f || rect.height <= 0f) return;
            var previous = GUI.color;
            GUI.color *= color;
            GUI.DrawTexture(rect, ArtCatalog.WhiteTex);
            GUI.color = previous;
        }

        public void Release()
        {
            foreach (var texture in _badgeTextures) if (texture != null) Object.Destroy(texture);
            _badgeTextures.Clear();
            _body = null;
        }
    }
}
