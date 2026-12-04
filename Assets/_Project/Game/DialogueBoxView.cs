using BTH.Core.Run;
using UnityEngine;

namespace BTH.Game
{
    /// <summary>Hộp thoại đồng cổ, đo chiều cao theo nội dung và chừa vùng riêng cho lựa chọn.</summary>
    public sealed class DialogueBoxView
    {
        private GUIStyle _text, _speaker;
        private Vector2 _scroll;
        private string _nodeId;

        public Rect Bounds { get; private set; }

        public void Reset()
        {
            _nodeId = null;
            _scroll = Vector2.zero;
        }

        public Rect Measure(DialogueNode node, MenuModalView theme)
        {
            EnsureStyles(theme);
            bool portrait = !string.Equals(node.Speaker, BTH.Content.Dialogues.DialogueCatalog.Narrator,
                System.StringComparison.Ordinal);
            float textWidth = 1232f - (portrait ? 190f : 58f);
            float textHeight = Mathf.Clamp(_text.CalcHeight(new GUIContent(node.Text), textWidth - 16f), 56f, 132f);
            float controlsHeight = node.Choices.Count > 0 ? node.Choices.Count * 44f + 38f : 54f;
            float height = 58f + textHeight + controlsHeight + 20f;
            Bounds = new Rect(24f, 702f - height, 1232f, height);
            return Bounds;
        }

        public void Draw(DialogueRunner runner, IRunKnowledge knowledge, MenuModalView theme,
            string speakerName, string visibleText, bool lineComplete,
            System.Action onAdvance, System.Action<int> onChoose)
        {
            var node = runner.Current;
            if (_nodeId != node.Id)
            {
                _nodeId = node.Id;
                _scroll = Vector2.zero;
            }

            Rect box = Measure(node, theme);
            GUI.Box(box, GUIContent.none, theme.PanelStyle);
            theme.Divider(new Rect(box.x + 28f, box.y + 8f, box.width - 56f, 1f));
            bool narration = string.Equals(node.Speaker, BTH.Content.Dialogues.DialogueCatalog.Narrator,
                System.StringComparison.Ordinal);
            float textX = box.x + (narration ? 28f : 164f);
            float textWidth = box.xMax - textX - 28f;

            if (!narration)
            {
                Rect portrait = new Rect(box.x + 24f, box.y + 26f, 116f, 116f);
                theme.Card(portrait);
                GUI.DrawTexture(new Rect(portrait.x + 5f, portrait.y + 5f, 106f, 106f),
                    ArtCatalog.GetPortrait(node.Speaker), ScaleMode.ScaleToFit);
            }

            GUI.Label(new Rect(textX, box.y + 18f, textWidth, 30f), speakerName, _speaker);
            float controlsHeight = node.Choices.Count > 0 ? node.Choices.Count * 44f + 38f : 54f;
            Rect textRect = new Rect(textX, box.y + 57f, textWidth,
                box.height - 78f - controlsHeight);
            float fullHeight = _text.CalcHeight(new GUIContent(node.Text), textRect.width - 16f);
            if (fullHeight > textRect.height + 1f)
            {
                _scroll = theme.BeginScroll(textRect, _scroll,
                    new Rect(0, 0, textRect.width - 16f, fullHeight + 4f));
                GUI.Label(new Rect(0, 0, textRect.width - 16f, fullHeight + 4f), visibleText, _text);
                theme.EndScroll();
            }
            else
                GUI.Label(textRect, visibleText, _text);

            float controlsY = textRect.yMax + 8f;
            if (node.Choices.Count > 0)
            {
                int visibleIndex = 0;
                for (int i = 0; i < node.Choices.Count; i++)
                {
                    var choice = node.Choices[i];
                    bool available = choice.IsAvailable(knowledge);
                    if (!available && choice.HideWhenFalse) continue;
                    int index = visibleIndex++;
                    bool previous = GUI.enabled;
                    GUI.enabled = previous && lineComplete && available;
                    if (theme.Button(new Rect(textX, controlsY + index * 44f, textWidth, 38f),
                        $"[{index + 1}] {choice.Text}", true))
                    {
                        GUI.enabled = previous;
                        onChoose?.Invoke(index);
                        return;
                    }
                    GUI.enabled = previous;
                }
                GUI.Label(new Rect(textX, box.yMax - 32f, textWidth - 300f, 22f),
                    lineComplete ? "Chọn bằng chuột hoặc phím số tương ứng." : "Đọc hết lời thoại để mở lựa chọn.", theme.Small);
                if (!lineComplete && theme.Button(new Rect(box.xMax - 286f, box.yMax - 39f, 258f, 30f),
                    "Hiện hết lời [Space]"))
                {
                    onAdvance?.Invoke();
                    return;
                }
            }
            else
            {
                theme.Divider(new Rect(textX, box.yMax - 55f, textWidth, 1f));
                GUI.Label(new Rect(textX, box.yMax - 42f, textWidth - 290f, 26f),
                    "Nhấp lời thoại hoặc nhấn [Space] / [Enter]", theme.Small);
                if (theme.Button(new Rect(box.xMax - 286f, box.yMax - 43f, 258f, 32f),
                    lineComplete ? "Tiếp tục [Space]" : "Hiện hết lời [Space]", true))
                {
                    onAdvance?.Invoke();
                    return;
                }
            }

            if (GUI.enabled && Event.current.type == EventType.MouseDown && Event.current.button == 0 &&
                textRect.Contains(Event.current.mousePosition) && (!lineComplete || node.Choices.Count == 0))
            {
                Event.current.Use();
                onAdvance?.Invoke();
            }
        }

        private void EnsureStyles(MenuModalView theme)
        {
            if (_text != null) return;
            _text = new GUIStyle(theme.Body)
            {
                fontSize = 18,
                alignment = TextAnchor.UpperLeft,
                wordWrap = true,
                padding = new RectOffset()
            };
            _text.normal.textColor = new Color(0.91f, 0.90f, 0.83f);
            _speaker = new GUIStyle(theme.Heading) { fontSize = 20, alignment = TextAnchor.MiddleLeft };
            _speaker.normal.textColor = new Color(0.87f, 0.76f, 0.48f);
        }
    }
}
