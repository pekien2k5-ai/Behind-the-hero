using TMPro;
using UnityEngine;

namespace BTH.UI
{
    /// <summary>Nhãn nhỏ gắn theo tọa độ bàn cờ (thẻ đếm sập sàn, rương, sát thương bẫy, thanh máu unit).</summary>
    public sealed class BthWorldOverlayItem : MonoBehaviour
    {
        [SerializeField] private RectTransform _rectTransform;
        [SerializeField] private UnityEngine.UI.Image _borderImage;
        [SerializeField] private TMP_Text _labelText;
        [SerializeField] private BthHealthMeter _healthMeter;

        public RectTransform Rect => _rectTransform;

        public void SetTag(string text, Color accent)
        {
            if (_borderImage != null)
            {
                _borderImage.color = new Color(accent.r, accent.g, accent.b, 0.85f);
            }
            if (_labelText != null && _labelText.text != text)
            {
                _labelText.text = text;
            }
        }

        public void SetUnitHealth(int hp, int maxHp, Color fillColor)
        {
            if (_healthMeter != null)
            {
                _healthMeter.SetValue(hp, maxHp, fillColor);
            }
            if (_labelText != null)
            {
                string txt = $"{hp}/{maxHp}";
                if (_labelText.text != txt) _labelText.text = txt;
            }
        }

        public void SetPopup(string text, Color color)
        {
            if (_labelText != null)
            {
                if (_labelText.text != text) _labelText.text = text;
                _labelText.color = color;
            }
        }
    }
}
