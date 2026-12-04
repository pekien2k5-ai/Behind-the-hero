using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace BTH.UI
{
    /// <summary>Hàng lệnh chiến đấu uGUI hiển thị tên lệnh, ghi chú hồi chiêu và phím tắt.</summary>
    public sealed class BthCommandButton : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private UnityEngine.UI.Button _button;
        [SerializeField] private UnityEngine.UI.Image _image;
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _keyText;
        [SerializeField] private BthUiTheme _theme;

        private bool _selected;
        private bool _hovered;
        private bool _pressed;

        public UnityEngine.UI.Button Button => _button;

        private void Awake()
        {
            if (_button == null) _button = GetComponent<UnityEngine.UI.Button>();
            if (_image == null) _image = GetComponent<UnityEngine.UI.Image>();
        }

        private void OnDisable()
        {
            _hovered = false;
            _pressed = false;
            RefreshTextColor();
        }

        public void Configure(string title, string key, bool selected, bool interactable, string note = "")
        {
            if (_titleText != null && _titleText.text != title) _titleText.text = title;

            string right = string.IsNullOrEmpty(note) ? key : note + " · " + key;
            if (_keyText != null && _keyText.text != right) _keyText.text = right;

            if (_button != null && _button.interactable != interactable)
            {
                _button.interactable = interactable;
            }

            if (_selected != selected && _theme != null)
            {
                _selected = selected;
                var idle = selected ? _theme.PrimaryIdle : _theme.StandardIdle;
                var hover = selected ? _theme.PrimaryHover : _theme.StandardHover;
                var pressed = selected ? _theme.PrimaryPressed : _theme.StandardPressed;
                if (_image != null && idle != null) _image.sprite = idle;
                if (_button != null)
                {
                    _button.spriteState = new UnityEngine.UI.SpriteState
                    {
                        highlightedSprite = hover,
                        selectedSprite = hover,
                        pressedSprite = pressed,
                        disabledSprite = idle
                    };
                }
            }

            RefreshTextColor();
        }

        public void OnPointerEnter(PointerEventData eventData) { _hovered = true; RefreshTextColor(); }
        public void OnPointerExit(PointerEventData eventData) { _hovered = false; _pressed = false; RefreshTextColor(); }
        public void OnPointerDown(PointerEventData eventData) { _pressed = true; RefreshTextColor(); }
        public void OnPointerUp(PointerEventData eventData) { _pressed = false; RefreshTextColor(); }

        private void RefreshTextColor()
        {
            if (_titleText == null || _theme == null) return;
            bool interactable = _button == null || _button.IsInteractable();
            if (!interactable)
            {
                Color c = _theme.SecondaryText;
                _titleText.color = new Color(c.r, c.g, c.b, 0.42f);
                if (_keyText != null) _keyText.color = new Color(0.74f, 0.68f, 0.50f, 0.42f);
                return;
            }

            Color normal = _selected ? _theme.PrimaryText : _theme.SecondaryText;
            _titleText.color = _pressed ? _theme.PressedText : (_hovered ? _theme.HoverText : normal);
            if (_keyText != null) _keyText.color = new Color(0.74f, 0.68f, 0.50f, 1f);
        }
    }
}
