using TMPro;
using UnityEngine;

namespace BTH.UI
{
    /// <summary>Bộ giao diện đồng cổ dùng chung cho các màn hình uGUI của Behind the Hero.</summary>
    [CreateAssetMenu(fileName = "BthUiTheme", menuName = "BTH/UI Theme")]
    public sealed class BthUiTheme : ScriptableObject
    {
        [Header("Fonts")]
        public TMP_FontAsset TitleFont;
        public TMP_FontAsset BodyFont;
        public TMP_FontAsset BodyBoldFont;

        [Header("Frames & Icons")]
        public Sprite TitleFrame;
        public Sprite PanelFrame;
        public Sprite HudPanelFrame;
        public Sprite CardFrame;
        public Sprite Crest;
        public Sprite CheckOff;
        public Sprite CheckOn;
        public Sprite MenuShade;
        public Sprite WhitePixel;

        [Header("Standard Button Sprites")]
        public Sprite StandardIdle;
        public Sprite StandardHover;
        public Sprite StandardPressed;

        [Header("Primary Button Sprites")]
        public Sprite PrimaryIdle;
        public Sprite PrimaryHover;
        public Sprite PrimaryPressed;

        [Header("Compact Button Sprites")]
        public Sprite CompactIdle;
        public Sprite CompactHover;
        public Sprite CompactPressed;

        [Header("Palette")]
        public Color Gold = new Color(0.88f, 0.76f, 0.48f, 1f);
        public Color TitleSmall = new Color(0.92f, 0.90f, 0.80f, 1f);
        public Color TitleLarge = new Color(0.98f, 0.95f, 0.86f, 1f);
        public Color Subtitle = new Color(0.74f, 0.78f, 0.74f, 1f);
        public Color Credit = new Color(0.58f, 0.64f, 0.61f, 1f);
        public Color PrimaryText = new Color(0.98f, 0.91f, 0.72f, 1f);
        public Color SecondaryText = new Color(0.86f, 0.87f, 0.81f, 1f);
        public Color HoverText = new Color(1.00f, 0.95f, 0.80f, 1f);
        public Color PressedText = Color.white;
        public Color PlayerHealth = new Color(0.28f, 0.48f, 0.34f, 1f);
        public Color BossHealth = new Color(0.72f, 0.26f, 0.24f, 1f);
    }
}
