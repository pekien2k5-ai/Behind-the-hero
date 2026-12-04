using TMPro;

namespace BTH.UI
{
    /// <summary>Hàm tiện ích tránh gán lại text gây rebuild mesh TMP mỗi frame.</summary>
    internal static class BthUiUtils
    {
        public static void SetText(TMP_Text target, string value)
        {
            if (target == null) return;
            string next = value ?? string.Empty;
            if (!string.Equals(target.text, next, System.StringComparison.Ordinal))
            {
                target.text = next;
            }
        }
    }
}
