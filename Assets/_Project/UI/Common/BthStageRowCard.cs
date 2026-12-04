using TMPro;
using UnityEngine;

namespace BTH.UI
{
    /// <summary>Thẻ chọn ải trong Modal Chọn ải chiến đấu.</summary>
    public sealed class BthStageRowCard : MonoBehaviour
    {
        [SerializeField] private UnityEngine.UI.Button _button;
        [SerializeField] private UnityEngine.UI.Image _frameImage;
        [SerializeField] private UnityEngine.UI.Image _thumbnail;
        [SerializeField] private TMP_Text _kickerText;
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _metaText;
        [SerializeField] private BthUiTheme _theme;

        public UnityEngine.UI.Button Button => _button;

        public void SetData(Sprite thumbnail, string kicker, string title, string meta, bool selected)
        {
            if (_thumbnail != null) _thumbnail.sprite = thumbnail;
            BthUiUtils.SetText(_kickerText, kicker);
            BthUiUtils.SetText(_titleText, title);
            BthUiUtils.SetText(_metaText, meta);

            if (_frameImage != null && _theme != null)
            {
                _frameImage.sprite = _theme.CardFrame;
                _frameImage.color = selected ? new Color(1f, 0.86f, 0.52f, 1f) : Color.white;
            }
        }
    }
}
