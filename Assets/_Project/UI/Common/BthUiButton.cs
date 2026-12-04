using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace BTH.UI
{
    /// <summary>Nút uGUI đồng cổ đồng bộ sprite Swap và màu chữ theo trạng thái Normal/Hover/Pressed.</summary>
    public sealed class BthUiButton : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private UnityEngine.UI.Button _button;
        [SerializeField] private UnityEngine.UI.Image _image;
        [SerializeField] private TMP_Text _label;
        [SerializeField] private bool _isPrimary;
        [SerializeField] private bool _isCompact;
        [SerializeField] private Color _normalColor = new Color(0.76f, 0.78f, 0.71f, 1f);
        [SerializeField] private Color _hoverColor = new Color(0.98f, 0.92f, 0.75f, 1f);
        [SerializeField] private Color _pressedColor = Color.white;

        private bool _hovered;
        private bool _pressed;

        public UnityEngine.UI.Button Button => _button;
        public TMP_Text Label => _label;

        private void Awake()
        {
            if (_button == null) _button = GetComponent<UnityEngine.UI.Button>();
            if (_image == null) _image = GetComponent<UnityEngine.UI.Image>();
            if (_label == null) _label = GetComponentInChildren<TMP_Text>(true);
            RefreshVisualColor();
        }

        private void OnEnable()
        {
            RefreshVisualColor();
        }

        private void OnDisable()
        {
            _hovered = false;
            _pressed = false;
            RefreshVisualColor();
        }

        public void SetInteractable(bool interactable)
        {
            if (_button != null && _button.interactable != interactable)
            {
                _button.interactable = interactable;
            }
            if (!interactable)
            {
                _hovered = false;
                _pressed = false;
            }
            RefreshVisualColor();
        }

        public void SetLabel(string text)
        {
            if (_label != null && _label.text != text)
            {
                _label.text = text;
            }
        }

        public void SetPrimaryStyle(bool isPrimary, BthUiTheme theme)
        {
            if (_isPrimary == isPrimary || theme == null) return;
            _isPrimary = isPrimary;

            var idle = _isCompact
                ? (isPrimary ? theme.CompactHover : theme.CompactIdle)
                : (isPrimary ? theme.PrimaryIdle : theme.StandardIdle);
            var hover = _isCompact
                ? theme.CompactHover
                : (isPrimary ? theme.PrimaryHover : theme.StandardHover);
            var pressed = _isCompact
                ? theme.CompactPressed
                : (isPrimary ? theme.PrimaryPressed : theme.StandardPressed);

            if (_image != null && idle != null)
            {
                _image.sprite = idle;
            }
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
            if (_label != null && !_isCompact)
            {
                _label.fontSize = isPrimary ? 24f : 20f;
            }

            _normalColor = isPrimary ? theme.PrimaryText : theme.SecondaryText;
            _hoverColor = theme.HoverText;
            _pressedColor = theme.PressedText;
            RefreshVisualColor();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _hovered = true;
            RefreshVisualColor();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _hovered = false;
            _pressed = false;
            RefreshVisualColor();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _pressed = true;
            RefreshVisualColor();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _pressed = false;
            RefreshVisualColor();
        }

        private void RefreshVisualColor()
        {
            bool interactable = _button == null || _button.IsInteractable();
            if (_image != null)
            {
                _image.color = interactable ? Color.white : new Color(0.75f, 0.75f, 0.75f, 0.55f);
            }
            if (_label == null) return;
            if (!interactable)
            {
                _label.color = new Color(_normalColor.r, _normalColor.g, _normalColor.b, 0.42f);
                return;
            }
            _label.color = _pressed ? _pressedColor : (_hovered ? _hoverColor : _normalColor);
        }
    }
}
