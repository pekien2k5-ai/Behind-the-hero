using System.Collections.Generic;
using UnityEngine;

namespace BTH.Game
{
    /// <summary>Trình bày màn hình tiêu đề, nhận lệnh qua các nút IMGUI hiện có.</summary>
    public sealed class MainMenuView
    {
        private const int TitleFrameWidth = 536;
        private const int TitleFrameHeight = 250;
        private static readonly Rect TitleBounds = new Rect(66f, 66f, TitleFrameWidth, TitleFrameHeight);
        private Texture2D _background;
        private Texture2D _shade;
        private Texture2D _titleFrame;
        private readonly List<Texture2D> _ownedTextures = new List<Texture2D>();
        private Font _titleFont;
        private GUIStyle _titleSmall;
        private GUIStyle _titleLarge;
        private GUIStyle _subtitle;
        private GUIStyle _button;
        private GUIStyle _primary;
        private GUIStyle _utility;
        private GUIStyle _credit;

        public void DrawBackdrop(float time)
        {
            EnsureStyles();
            if (_background == null)
            {
                _background = Resources.Load<Texture2D>("Art/Menu/title_sanctuary");
                if (_background == null) _background = ArtCatalog.GetBackground("bg_oakhaven_ruins");
            }

            // Biên dư giữ kín màn hình khi cảnh nền dịch chậm vài pixel.
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            float width = Screen.width / scale;
            float height = Screen.height / scale;
            var frame = new Rect((1280f - width) * 0.5f, (720f - height) * 0.5f, width, height);
            float drift = Mathf.Sin(time * 0.09f) * 3f;
            GUI.DrawTexture(new Rect(frame.x - 8f + drift, frame.y - 5f, width + 16f, height + 10f), _background, ScaleMode.ScaleAndCrop);
            GUI.DrawTexture(frame, _shade);

            var previousColor = GUI.color;
            GUI.color = new Color(0.93f, 0.82f, 0.59f, 0.22f);
            for (int i = 0; i < 6; i++)
            {
                float x = 720f + i * 67f + Mathf.Sin(time * 0.12f + i) * 8f;
                float y = 630f - Mathf.Repeat(i * 81f + time * 3f, 370f);
                GUI.DrawTexture(new Rect(x, y, 2f, 2f), ArtCatalog.WhiteTex);
            }
            GUI.color = previousColor;

            DrawTitle();
            GUI.Label(new Rect(88f, 687f, 380f, 20f), "NHÓM 10  ·  65CNTT", _credit);
        }

        private void DrawTitle()
        {
            GUI.DrawTexture(TitleBounds, _titleFrame);
            // Cả ba dòng dùng chung tâm khung và chừa khoảng trống cho hoa văn hai bên.
            float x = TitleBounds.x + 28f;
            float width = TitleBounds.width - 56f;
            GUI.Label(new Rect(x, TitleBounds.y + 33f, width, 62f), "BEHIND", _titleSmall);
            GUI.Label(new Rect(x, TitleBounds.y + 94f, width, 84f), "THE HERO", _titleLarge);
            GUI.Label(new Rect(x, TitleBounds.y + 189f, width, 26f),
                "Kẻ Lang Thang & Lời Nguyền Thời Gian", _subtitle);
        }

        public bool Button(Rect rect, string text, string control, bool primary = false, bool compact = false)
        {
            EnsureStyles();
            GUI.SetNextControlName(control);
            var style = compact ? _utility : (primary ? _primary : _button);
            return GUI.Button(rect, text, style);
        }

        private void EnsureStyles()
        {
            if (_button != null) return;

            _titleFont = Font.CreateDynamicFontFromOSFont(new[] { "Georgia", "Baskerville", "Times New Roman" }, 72);
            _titleSmall = new GUIStyle
            {
                font = _titleFont,
                fontSize = 52,
                alignment = TextAnchor.MiddleCenter,
                padding = new RectOffset(0, 0, 0, 0)
            };
            _titleSmall.normal.textColor = new Color(0.88f, 0.86f, 0.76f);
            _titleLarge = new GUIStyle(_titleSmall) { fontSize = 72 };
            _titleLarge.normal.textColor = new Color(0.96f, 0.93f, 0.82f);
            _subtitle = new GUIStyle { font = GUI.skin.font, fontSize = 14, fontStyle = FontStyle.Italic,
                alignment = TextAnchor.MiddleCenter };
            _subtitle.normal.textColor = new Color(0.64f, 0.67f, 0.63f);

            _button = CreateButtonStyle(false, false);
            _primary = CreateButtonStyle(true, false);
            _utility = CreateButtonStyle(false, true);
            _credit = new GUIStyle(_subtitle) { fontSize = 10, fontStyle = FontStyle.Normal,
                alignment = TextAnchor.MiddleLeft };
            _credit.normal.textColor = new Color(0.40f, 0.45f, 0.43f);

            _shade = CreateShade();
            _ownedTextures.Add(_shade);
            _titleFrame = CreateTexture(TitleFrameWidth, TitleFrameHeight,
                MenuFrameArt.TitlePixels(TitleFrameWidth, TitleFrameHeight));
        }

        private GUIStyle CreateButtonStyle(bool primary, bool compact)
        {
            int width = compact ? 126 : 360;
            int height = compact ? 30 : 44;
            var idle = CreateTexture(width, height, MenuFrameArt.ButtonPixels(width, height, primary, false, false, compact));
            var hover = CreateTexture(width, height, MenuFrameArt.ButtonPixels(width, height, primary, true, false, compact));
            var pressed = CreateTexture(width, height, MenuFrameArt.ButtonPixels(width, height, primary, true, true, compact));
            // Không kế thừa skin.button: skin của Editor có thể chứa nền xám riêng cho màn hình HiDPI.
            var style = new GUIStyle
            {
                font = GUI.skin.font,
                fontSize = compact ? 13 : primary ? 24 : 20,
                alignment = compact ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft,
                padding = compact ? new RectOffset(12, 12, 0, 2) : new RectOffset(43, 34, 0, 2),
                border = compact ? new RectOffset(12, 12, 8, 8) : new RectOffset(38, 32, 12, 12)
            };
            var normalColor = primary ? new Color(0.94f, 0.87f, 0.68f) : new Color(0.76f, 0.78f, 0.71f);
            var hoverColor = new Color(0.98f, 0.92f, 0.75f);
            SetState(style.normal, idle, normalColor);
            SetState(style.hover, hover, hoverColor);
            SetState(style.focused, hover, hoverColor);
            SetState(style.active, pressed, Color.white);
            SetState(style.onNormal, idle, normalColor);
            SetState(style.onHover, hover, hoverColor);
            SetState(style.onFocused, hover, hoverColor);
            SetState(style.onActive, pressed, Color.white);
            return style;
        }

        private static void SetState(GUIStyleState state, Texture2D texture, Color color)
        {
            state.background = texture;
            state.scaledBackgrounds = System.Array.Empty<Texture2D>();
            state.textColor = color;
        }

        private Texture2D CreateTexture(int width, int height, Color32[] pixels)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            texture.SetPixels32(pixels);
            texture.Apply();
            _ownedTextures.Add(texture);
            return texture;
        }

        private static Texture2D CreateShade()
        {
            const int width = 256;
            var texture = new Texture2D(width, 2, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            var pixels = new Color[width * 2];
            for (int x = 0; x < width; x++)
            {
                float t = x / (float)(width - 1);
                float alpha = Mathf.Lerp(0.58f, 0.03f, Mathf.SmoothStep(0f, 1f, t));
                var color = new Color(0.015f, 0.025f, 0.028f, alpha);
                pixels[x] = color;
                pixels[x + width] = color;
            }
            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }

        public void Release()
        {
            if (_titleFont != null) Object.Destroy(_titleFont);
            foreach (var texture in _ownedTextures)
                if (texture != null) Object.Destroy(texture);
            _ownedTextures.Clear();
            _titleFont = null;
            _button = null;
        }
    }
}
