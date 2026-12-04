using TMPro;
using UnityEngine;

namespace BTH.UI
{
    /// <summary>Thẻ nội dung tiêu đề + đoạn văn bản tự giãn chiều cao trong ScrollRect của Modal.</summary>
    public sealed class BthModalTextCard : MonoBehaviour
    {
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _bodyText;

        public void SetContent(string title, string body)
        {
            bool isSectionHeader = string.IsNullOrEmpty(body);
            if (_titleText != null)
            {
                bool hasTitle = !string.IsNullOrEmpty(title);
                _titleText.gameObject.SetActive(hasTitle);
                if (hasTitle)
                {
                    _titleText.text = title;
                    _titleText.fontSize = isSectionHeader ? 13.5f : 17f;
                    _titleText.color = isSectionHeader
                        ? new Color(0.88f, 0.76f, 0.48f, 1f)
                        : new Color(0.98f, 0.95f, 0.86f, 1f);
                }
            }

            if (_bodyText != null)
            {
                _bodyText.gameObject.SetActive(!isSectionHeader);
                if (!isSectionHeader) _bodyText.text = body;
            }
        }
    }
}
