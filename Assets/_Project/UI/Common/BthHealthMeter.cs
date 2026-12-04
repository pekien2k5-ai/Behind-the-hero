using TMPro;
using UnityEngine;

namespace BTH.UI
{
    /// <summary>Thanh tiến trình / thanh máu uGUI có vạch ngưỡng chuyển pha tùy chọn.</summary>
    public sealed class BthHealthMeter : MonoBehaviour
    {
        [SerializeField] private UnityEngine.UI.Image _fillImage;
        [SerializeField] private RectTransform _fillArea;
        [SerializeField] private RectTransform _thresholdMarker;
        [SerializeField] private TMP_Text _valueText;

        public void SetValue(int current, int maximum, Color fillColor, string label = null, float threshold = -1f)
        {
            float ratio = Mathf.Clamp01(current / (float)Mathf.Max(1, maximum));
            if (_fillImage != null)
            {
                _fillImage.fillAmount = ratio;
                _fillImage.color = fillColor;
            }

            if (_thresholdMarker != null)
            {
                bool showThreshold = threshold >= 0f && threshold <= 1f;
                if (_thresholdMarker.gameObject.activeSelf != showThreshold)
                {
                    _thresholdMarker.gameObject.SetActive(showThreshold);
                }
                if (showThreshold && _fillArea != null)
                {
                    float width = _fillArea.rect.width;
                    _thresholdMarker.anchoredPosition = new Vector2(width * threshold, 0f);
                }
            }

            if (_valueText != null && label != null && _valueText.text != label)
            {
                _valueText.text = label;
            }
        }
    }
}
