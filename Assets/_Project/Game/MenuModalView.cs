using System.Collections.Generic;
using UnityEngine;

namespace BTH.Game
{
    /// <summary>Khung và các thành phần IMGUI dùng chung cho bảng chức năng của menu.</summary>
    public sealed class MenuModalView
    {
        private readonly List<Texture2D> _textures = new List<Texture2D>();
        private Font _font;
        private GUISkin _scrollSkin;
        private GUISkin _previousSkin;
        private Texture2D _crest, _unchecked, _checked;
        private GUIStyle _panel, _card, _selectedCard, _button, _primary, _invisible;
        private GUIStyle _title, _body, _heading, _muted, _kicker, _small, _value;
        private GUIStyle _slider, _sliderThumb;

        public GUIStyle Body { get { EnsureStyles(); return _body; } }
        public GUIStyle Heading { get { EnsureStyles(); return _heading; } }
        public GUIStyle Muted { get { EnsureStyles(); return _muted; } }
        public GUIStyle Kicker { get { EnsureStyles(); return _kicker; } }
        public GUIStyle Small { get { EnsureStyles(); return _small; } }
        public GUIStyle Value { get { EnsureStyles(); return _value; } }
        public GUIStyle PanelStyle { get { EnsureStyles(); return _panel; } }
        public GUIStyle CardStyle { get { EnsureStyles(); return _card; } }
        public GUIStyle ButtonStyle { get { EnsureStyles(); return _button; } }
        public GUIStyle PrimaryButtonStyle { get { EnsureStyles(); return _primary; } }
        public GUIStyle TitleStyle { get { EnsureStyles(); return _title; } }

        public bool BeginWindow(Rect bounds, string kicker, string title, string subtitle, bool closable = true)
        {
            EnsureStyles();
            var inverse = GUI.matrix.inverse;
            var start = inverse.MultiplyPoint3x4(Vector3.zero);
            var end = inverse.MultiplyPoint3x4(new Vector3(Screen.width, Screen.height, 0f));
            Fill(new Rect(start.x, start.y, end.x - start.x, end.y - start.y), new Color(0.005f, 0.012f, 0.014f, 0.76f));
            var previousColor = GUI.color;
            GUI.color *= new Color(0f, 0f, 0f, 0.46f);
            GUI.Box(new Rect(bounds.x + 6f, bounds.y + 9f, bounds.width, bounds.height), GUIContent.none, _panel);
            GUI.color = previousColor;
            GUI.Box(bounds, GUIContent.none, _panel);
            GUI.DrawTexture(new Rect(bounds.x + 29f, bounds.y + 28f, 40f, 40f), _crest);
            GUI.Label(new Rect(bounds.x + 86f, bounds.y + 21f, bounds.width - 180f, 18f), kicker, _kicker);
            GUI.Label(new Rect(bounds.x + 84f, bounds.y + 41f, bounds.width - 180f, 37f), title, _title);
            GUI.Label(new Rect(bounds.x + 32f, bounds.y + 87f, bounds.width - 64f, 23f), subtitle, _muted);
            Divider(new Rect(bounds.x + 32f, bounds.y + 121f, bounds.width - 64f, 1f));
            return closable && Button(new Rect(bounds.xMax - 69f, bounds.y + 26f, 38f, 34f), "×");
        }

        public Rect Content(Rect bounds) => new Rect(bounds.x + 30f, bounds.y + 134f, bounds.width - 60f, bounds.height - 204f);

        public void Footer(Rect bounds, string note)
        {
            Divider(new Rect(bounds.x + 32f, bounds.yMax - 61f, bounds.width - 64f, 1f));
            GUI.Label(new Rect(bounds.x + 32f, bounds.yMax - 47f, bounds.width - 240f, 30f), note, Small);
        }

        public bool CloseButton(Rect bounds, string label = "Trở lại [ESC]") =>
            Button(new Rect(bounds.xMax - 182f, bounds.yMax - 49f, 150f, 36f), label);

        public bool Button(Rect bounds, string label, bool primary = false)
        {
            EnsureStyles();
            return GUI.Button(bounds, label, primary ? _primary : _button);
        }

        public void Card(Rect bounds, bool selected = false)
        {
            EnsureStyles();
            GUI.Box(bounds, GUIContent.none, selected ? _selectedCard : _card);
        }

        public bool SelectableCard(Rect bounds, bool selected)
        {
            bool clicked = GUI.Button(bounds, GUIContent.none, Invisible());
            Card(bounds, selected || (GUI.enabled && bounds.Contains(Event.current.mousePosition)));
            return clicked;
        }

        public float TextCardHeight(float width, string title, string body) =>
            42f + Heading.CalcHeight(new GUIContent(title), width - 36f) + Body.CalcHeight(new GUIContent(body), width - 36f);

        public void TextCard(Rect bounds, string title, string body)
        {
            Card(bounds);
            float titleHeight = Heading.CalcHeight(new GUIContent(title), bounds.width - 36f);
            GUI.Label(new Rect(bounds.x + 18f, bounds.y + 14f, bounds.width - 36f, titleHeight), title, Heading);
            GUI.Label(new Rect(bounds.x + 18f, bounds.y + 24f + titleHeight, bounds.width - 36f, bounds.height - titleHeight - 34f), body, Body);
        }

        public Vector2 BeginScroll(Rect view, Vector2 scroll, Rect content)
        {
            EnsureStyles();
            _previousSkin = GUI.skin;
            GUI.skin = _scrollSkin;
            return GUI.BeginScrollView(view, scroll, content, false, false);
        }

        public void EndScroll()
        {
            GUI.EndScrollView();
            GUI.skin = _previousSkin;
        }

        public float Slider(Rect bounds, string label, float value)
        {
            GUI.Label(new Rect(bounds.x, bounds.y, bounds.width - 60f, 24f), label, Body);
            GUI.Label(new Rect(bounds.xMax - 55f, bounds.y, 55f, 24f), $"{Mathf.RoundToInt(value * 100f)}%", Value);
            return GUI.HorizontalSlider(new Rect(bounds.x, bounds.y + 34f, bounds.width, 18f), value, 0f, 1f, _slider, _sliderThumb);
        }

        public bool Toggle(Rect bounds, string label, bool value)
        {
            bool next = GUI.Toggle(bounds, value, GUIContent.none, Invisible());
            GUI.DrawTexture(new Rect(bounds.x, bounds.y + (bounds.height - 24f) * 0.5f, 24f, 24f), next ? _checked : _unchecked);
            GUI.Label(new Rect(bounds.x + 35f, bounds.y, bounds.width - 35f, bounds.height), label, Body);
            return next;
        }

        public void Landscape(Rect bounds, Sprite sprite)
        {
            if (sprite == null) return;
            Rect source = sprite.textureRect;
            float sourceAspect = source.width / source.height;
            float targetAspect = bounds.width / bounds.height;
            if (targetAspect > sourceAspect)
            {
                float height = source.width / targetAspect;
                source.y += (source.height - height) * 0.5f;
                source.height = height;
            }
            else
            {
                float width = source.height * targetAspect;
                source.x += (source.width - width) * 0.5f;
                source.width = width;
            }
            GUI.DrawTextureWithTexCoords(bounds, sprite.texture, new Rect(source.x / sprite.texture.width,
                source.y / sprite.texture.height, source.width / sprite.texture.width, source.height / sprite.texture.height));
        }

        public void Divider(Rect rect) => Fill(rect, new Color(0.57f, 0.51f, 0.34f, 0.36f));

        private static void Fill(Rect bounds, Color color)
        {
            var previous = GUI.color;
            GUI.color *= color;
            GUI.DrawTexture(bounds, ArtCatalog.WhiteTex);
            GUI.color = previous;
        }

        private GUIStyle Invisible() { EnsureStyles(); return _invisible; }

        private void EnsureStyles()
        {
            if (_panel != null) return;
            _font = Font.CreateDynamicFontFromOSFont(new[] { "Georgia", "Baskerville", "Times New Roman" }, 30);
            _title = Label(28, new Color(0.95f, 0.91f, 0.78f));
            _title.font = _font;
            _body = Label(15, new Color(0.80f, 0.82f, 0.76f));
            _body.wordWrap = true;
            _body.alignment = TextAnchor.UpperLeft;
            _heading = Label(18, new Color(0.91f, 0.87f, 0.72f));
            _heading.fontStyle = FontStyle.Bold;
            _heading.wordWrap = true;
            _muted = Label(14, new Color(0.61f, 0.68f, 0.64f));
            _kicker = Label(11, new Color(0.69f, 0.61f, 0.40f));
            _small = Label(12, new Color(0.58f, 0.65f, 0.61f));
            _small.wordWrap = true;
            _value = Label(14, new Color(0.88f, 0.78f, 0.52f));
            _value.alignment = TextAnchor.MiddleRight;

            var panel = Texture(128, 128, MenuFrameArt.PanelPixels(128, 128, false));
            var card = Texture(64, 64, MenuFrameArt.PanelPixels(64, 64, true));
            var selected = Texture(160, 44, MenuFrameArt.ButtonPixels(160, 44, true, true, false, true));
            _panel = Background(panel, new RectOffset(30, 30, 30, 30));
            _card = Background(card, new RectOffset(14, 14, 14, 14));
            _selectedCard = Background(selected, new RectOffset(12, 12, 10, 10));
            _button = CreateButton(false);
            _primary = CreateButton(true);
            _invisible = new GUIStyle();
            var clear = Solid(Color.clear);
            SetAll(_invisible, clear, clear, clear, Color.white);
            _crest = Texture(40, 40, MenuFrameArt.CrestPixels(40));
            _unchecked = Texture(28, 28, MenuFrameArt.CheckPixels(false));
            _checked = Texture(28, 28, MenuFrameArt.CheckPixels(true));
            _slider = Background(Solid(new Color(0.09f, 0.14f, 0.14f)), new RectOffset());
            _slider.fixedHeight = 5f;
            _slider.margin = new RectOffset(0, 0, 7, 0);
            _sliderThumb = Background(Solid(new Color(0.75f, 0.66f, 0.43f)), new RectOffset());
            _sliderThumb.fixedWidth = 12f;
            _sliderThumb.fixedHeight = 18f;
            _scrollSkin = Object.Instantiate(GUI.skin);
            _scrollSkin.hideFlags = HideFlags.HideAndDontSave;
            _scrollSkin.scrollView = Background(clear, new RectOffset());
            _scrollSkin.verticalScrollbar = Background(Solid(new Color(0.07f, 0.11f, 0.11f)), new RectOffset());
            _scrollSkin.verticalScrollbar.fixedWidth = 9f;
            _scrollSkin.verticalScrollbarThumb = Background(Solid(new Color(0.48f, 0.44f, 0.30f)), new RectOffset());
            _scrollSkin.verticalScrollbarThumb.fixedHeight = 28f;
            _scrollSkin.verticalScrollbarUpButton = new GUIStyle();
            _scrollSkin.verticalScrollbarDownButton = new GUIStyle();
        }

        private static GUIStyle Label(int size, Color color)
        {
            var style = new GUIStyle { font = GUI.skin.font, fontSize = size, alignment = TextAnchor.MiddleLeft };
            style.normal.textColor = color;
            return style;
        }

        private GUIStyle CreateButton(bool primary)
        {
            var normal = Texture(160, 36, MenuFrameArt.ButtonPixels(160, 36, primary, false, false, true));
            var hover = Texture(160, 36, MenuFrameArt.ButtonPixels(160, 36, primary, true, false, true));
            var active = Texture(160, 36, MenuFrameArt.ButtonPixels(160, 36, primary, true, true, true));
            var style = new GUIStyle { font = GUI.skin.font, fontSize = 15, alignment = TextAnchor.MiddleCenter,
                border = new RectOffset(12, 12, 10, 10), padding = new RectOffset(12, 12, 0, 2) };
            SetAll(style, normal, hover, active, primary ? new Color(0.95f, 0.87f, 0.66f) : new Color(0.79f, 0.82f, 0.74f));
            return style;
        }

        private static GUIStyle Background(Texture2D texture, RectOffset border)
        {
            var style = new GUIStyle { border = border };
            SetAll(style, texture, texture, texture, Color.white);
            return style;
        }

        private static void SetAll(GUIStyle style, Texture2D normal, Texture2D hover, Texture2D active, Color color)
        {
            Set(style.normal, normal, color); Set(style.onNormal, normal, color);
            Set(style.hover, hover, new Color(0.99f, 0.94f, 0.79f)); Set(style.onHover, hover, Color.white);
            Set(style.focused, hover, color); Set(style.onFocused, hover, color);
            Set(style.active, active, Color.white); Set(style.onActive, active, Color.white);
        }

        private static void Set(GUIStyleState state, Texture2D texture, Color color)
        {
            state.background = texture;
            state.scaledBackgrounds = System.Array.Empty<Texture2D>();
            state.textColor = color;
        }

        private Texture2D Solid(Color color)
        {
            Color32 pixel = color;
            return Texture(2, 2, new[] { pixel, pixel, pixel, pixel });
        }

        private Texture2D Texture(int width, int height, Color32[] pixels)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            texture.SetPixels32(pixels);
            texture.Apply();
            _textures.Add(texture);
            return texture;
        }

        public void Release()
        {
            foreach (var texture in _textures) ReleaseOwned(texture);
            _textures.Clear();
            ReleaseOwned(_font);
            ReleaseOwned(_scrollSkin);
            _panel = null;
        }

        private static void ReleaseOwned(Object resource)
        {
            if (resource == null) return;
            if (Application.isPlaying) Object.Destroy(resource);
            else Object.DestroyImmediate(resource);
        }
    }
}
