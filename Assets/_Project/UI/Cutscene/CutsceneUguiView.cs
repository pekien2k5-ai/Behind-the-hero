using System;
using BTH.Content.Dialogues;
using BTH.Content.Units;
using BTH.Core.Grid;
using BTH.Core.Run;
using BTH.Game;
using TMPro;
using UnityEngine;

namespace BTH.UI
{
    /// <summary>Trình diễn Cutscene, dàn cảnh nhân vật và hộp thoại lựa chọn bằng uGUI.</summary>
    public sealed class CutsceneUguiView : MonoBehaviour
    {
        [Serializable]
        public struct ActorSlot
        {
            public RectTransform Root;
            public UnityEngine.UI.Image Shadow;
            public UnityEngine.UI.Image SpriteImage;
            public GameObject NameTagRoot;
            public TMP_Text NameTagText;
        }

        private const float UiW = 1280f;
        private const float UiH = 720f;

        [SerializeField] private CanvasGroup _canvasGroup;

        [Header("Backdrop & Stage")]
        [SerializeField] private RectTransform _stageMaskRect;
        [SerializeField] private UnityEngine.UI.RawImage _backdropImage;
        [SerializeField] private RectTransform _backdropRect;
        [SerializeField] private UnityEngine.UI.Image _atmosphereTint;
        [SerializeField] private UnityEngine.UI.Image[] _floorTiles;
        [SerializeField] private UnityEngine.UI.RawImage[] _props;
        [SerializeField] private RectTransform _groundShade;
        [SerializeField] private RectTransform[] _particles;
        [SerializeField] private UnityEngine.UI.Image[] _particleImages;
        [SerializeField] private ActorSlot[] _actors;
        [SerializeField] private UnityEngine.UI.Image _vfxImage;
        [SerializeField] private UnityEngine.UI.Image _fadeOverlay;

        [Header("Header")]
        [SerializeField] private GameObject _headerRoot;
        [SerializeField] private TMP_Text _chapterText;
        [SerializeField] private TMP_Text _locationText;
        [SerializeField] private BthUiButton _skipButton;
        [SerializeField] private BthUiButton _pauseButton;

        [Header("Dialogue Box")]
        [SerializeField] private RectTransform _dialogueBoxRect;
        [SerializeField] private GameObject _portraitCard;
        [SerializeField] private UnityEngine.UI.RawImage _portraitImage;
        [SerializeField] private RectTransform _textColumnRect;
        [SerializeField] private TMP_Text _speakerText;
        [SerializeField] private UnityEngine.UI.ScrollRect _dialogueScroll;
        [SerializeField] private RectTransform _dialogueScrollRect;
        [SerializeField] private TMP_Text _dialogueBodyText;
        [SerializeField] private BthDialogueClickHandler _dialogueClickHandler;
        [SerializeField] private RectTransform _choicesContainer;
        [SerializeField] private BthUiButton[] _choiceButtons;
        [SerializeField] private RectTransform _footerDivider;
        [SerializeField] private TMP_Text _hintText;
        [SerializeField] private BthUiButton _advanceButton;

        private GameBootstrap _bound;
        private string _lastNodeId;

        public void Bind(GameBootstrap bootstrap)
        {
            if (bootstrap == null || _bound == bootstrap) return;
            _bound = bootstrap;

            if (_skipButton != null && _skipButton.Button != null)
            {
                _skipButton.Button.onClick.RemoveAllListeners();
                _skipButton.Button.onClick.AddListener(() => _bound.SkipCutscene());
            }
            if (_pauseButton != null && _pauseButton.Button != null)
            {
                _pauseButton.Button.onClick.RemoveAllListeners();
                _pauseButton.Button.onClick.AddListener(() => _bound.TogglePause());
            }
            if (_advanceButton != null && _advanceButton.Button != null)
            {
                _advanceButton.Button.onClick.RemoveAllListeners();
                _advanceButton.Button.onClick.AddListener(() => _bound.AdvanceOrCompleteCutscene());
            }
            if (_dialogueClickHandler != null)
            {
                _dialogueClickHandler.Clicked -= OnTextAreaClicked;
                _dialogueClickHandler.Clicked += OnTextAreaClicked;
            }
            if (_choiceButtons != null)
            {
                for (int i = 0; i < _choiceButtons.Length; i++)
                {
                    int idx = i;
                    var btn = _choiceButtons[i];
                    if (btn != null && btn.Button != null)
                    {
                        btn.Button.onClick.RemoveAllListeners();
                        btn.Button.onClick.AddListener(() => _bound.ChooseCutsceneOption(idx));
                    }
                }
            }
        }

        private void OnTextAreaClicked()
        {
            if (_bound == null || !_bound.HasActiveDialogue) return;
            var node = _bound.ActiveDialogue?.Current;
            if (node == null) return;
            if (!_bound.Cutscene.IsLineComplete || node.Choices.Count == 0)
            {
                _bound.AdvanceOrCompleteCutscene();
            }
        }

        public void Refresh(GameBootstrap bootstrap)
        {
            if (bootstrap == null) return;
            Bind(bootstrap);

            bool hasDialogue = bootstrap.HasActiveDialogue;
            bool isEndingBackdrop = bootstrap.IsEndingBackdropActive;
            bool shouldShow = bootstrap.ScreenState != AppScreenState.MainMenu &&
                              (hasDialogue || isEndingBackdrop) &&
                              bootstrap.Cutscene?.Scene != null;
            if (gameObject.activeSelf != shouldShow)
            {
                gameObject.SetActive(shouldShow);
            }
            if (!shouldShow)
            {
                _lastNodeId = null;
                return;
            }

            if (_canvasGroup != null)
            {
                bool interactive = hasDialogue && !bootstrap.IsPaused && !bootstrap.HasOverlayModal && !bootstrap.IsTransitioning;
                _canvasGroup.interactable = interactive;
                _canvasGroup.blocksRaycasts = interactive;
            }

            var cutscene = bootstrap.Cutscene;
            var runner = bootstrap.ActiveDialogue;
            var node = hasDialogue ? runner?.Current : null;

            var stageRect = _stageMaskRect != null ? _stageMaskRect : (RectTransform)transform;
            float stageH = Mathf.Max(UiH, stageRect != null ? stageRect.rect.height : UiH);
            float maxGround = Mathf.Max(474f, stageH - 246f);
            float ground = maxGround;
            if (hasDialogue && node != null)
            {
                int visibleChoiceCount = CountVisibleChoices(node, bootstrap.Session?.Knowledge);
                float boxHeight = MeasureDialogueBox(node, visibleChoiceCount);
                ground = Mathf.Min(maxGround, stageH - 18f - boxHeight - 20f);
                UpdateDialogueUi(bootstrap, cutscene, runner, node, boxHeight, visibleChoiceCount);
            }
            else
            {
                if (_headerRoot != null) _headerRoot.SetActive(false);
                if (_dialogueBoxRect != null) _dialogueBoxRect.gameObject.SetActive(false);
            }

            UpdateStageVisuals(cutscene, hasDialogue && node != null, ground, node != null ? node.Speaker : DialogueCatalog.Narrator);

            if (_fadeOverlay != null)
            {
                bool showFade = hasDialogue && cutscene.FadeElapsed < 0.32f;
                _fadeOverlay.gameObject.SetActive(showFade);
                if (showFade)
                {
                    _fadeOverlay.color = new Color(0.01f, 0.02f, 0.02f, 1f - cutscene.FadeElapsed / 0.32f);
                }
            }
        }

        private static int CountVisibleChoices(DialogueNode node, IRunKnowledge knowledge)
        {
            if (node == null || node.Choices.Count == 0) return 0;
            int count = 0;
            for (int i = 0; i < node.Choices.Count; i++)
            {
                var choice = node.Choices[i];
                if (choice.IsAvailable(knowledge) || !choice.HideWhenFalse) count++;
            }
            return count;
        }

        private float MeasureDialogueBox(DialogueNode node, int visibleChoiceCount)
        {
            bool hasPortrait = !string.Equals(node.Speaker, DialogueCatalog.Narrator, StringComparison.Ordinal);
            float boxWidth = _dialogueBoxRect != null && _dialogueBoxRect.rect.width > 100f
                ? _dialogueBoxRect.rect.width
                : 1232f;
            float textWidth = boxWidth - (hasPortrait ? 190f : 58f);
            float textHeight = 46f;
            if (_dialogueBodyText != null && !string.IsNullOrEmpty(node.Text))
            {
                Vector2 pref = _dialogueBodyText.GetPreferredValues(node.Text, textWidth - 16f, 0f);
                textHeight = Mathf.Clamp(pref.y + 8f, 46f, 140f);
            }
            float controlsHeight = visibleChoiceCount > 0 ? visibleChoiceCount * 48f + 46f : 52f;
            return 56f + textHeight + controlsHeight + 16f;
        }

        private void UpdateDialogueUi(GameBootstrap bootstrap, CutsceneController cutscene, DialogueRunner runner, DialogueNode node, float boxHeight, int visibleChoiceCount)
        {
            if (_headerRoot != null) _headerRoot.SetActive(true);
            if (_dialogueBoxRect != null) _dialogueBoxRect.gameObject.SetActive(true);

            var scene = cutscene.Scene;
            if (_chapterText != null)
            {
                string sid = cutscene.StageId;
                string chapter = sid == "stage-1" ? "HỒI I · LỜI NGUYỀN"
                    : sid == "stage-5" ? "HỒI III · ÁNH HÀO QUANG VÀ SỰ THẬT" : "HỒI II · HÀNH TRÌNH THẢO PHẠT";
                BthUiUtils.SetText(_chapterText, chapter);
            }
            BthUiUtils.SetText(_locationText, scene.Location);
            if (_skipButton != null) _skipButton.gameObject.SetActive(node.Choices.Count == 0);

            if (_lastNodeId != node.Id)
            {
                _lastNodeId = node.Id;
                if (_dialogueScroll != null) _dialogueScroll.verticalNormalizedPosition = 1f;
            }

            if (_dialogueBoxRect != null)
            {
                _dialogueBoxRect.anchoredPosition = new Vector2(0f, 18f);
                _dialogueBoxRect.sizeDelta = new Vector2(-48f, boxHeight);
            }

            bool narration = string.Equals(node.Speaker, DialogueCatalog.Narrator, StringComparison.Ordinal);
            if (_portraitCard != null) _portraitCard.SetActive(!narration);
            if (!narration && _portraitImage != null)
            {
                _portraitImage.texture = ArtCatalog.GetPortrait(node.Speaker);
            }

            float textLeft = narration ? 28f : 164f;
            float controlsHeight = visibleChoiceCount > 0 ? visibleChoiceCount * 48f + 46f : 52f;
            float scrollHeight = Mathf.Max(46f, boxHeight - 72f - controlsHeight);

            if (_textColumnRect != null)
            {
                _textColumnRect.offsetMin = new Vector2(textLeft, 0f);
                _textColumnRect.offsetMax = new Vector2(-28f, 0f);
            }
            BthUiUtils.SetText(_speakerText, CutsceneController.ResolveActorName(node.Speaker));
            if (_dialogueScrollRect != null)
            {
                _dialogueScrollRect.anchoredPosition = new Vector2(0f, -54f);
                _dialogueScrollRect.sizeDelta = new Vector2(0f, scrollHeight);
            }
            BthUiUtils.SetText(_dialogueBodyText, cutscene.GetVisibleText(node));

            bool lineComplete = cutscene.IsLineComplete;
            bool hasChoices = node.Choices.Count > 0;
            if (_choicesContainer != null)
            {
                _choicesContainer.gameObject.SetActive(hasChoices);
                _choicesContainer.anchoredPosition = new Vector2(0f, -(54f + scrollHeight + 8f));
            }
            if (_footerDivider != null) _footerDivider.gameObject.SetActive(!hasChoices);

            if (hasChoices && _choiceButtons != null)
            {
                var knowledge = bootstrap.Session?.Knowledge;
                int visibleIdx = 0;
                for (int i = 0; i < node.Choices.Count && visibleIdx < _choiceButtons.Length; i++)
                {
                    var choice = node.Choices[i];
                    bool available = choice.IsAvailable(knowledge);
                    if (!available && choice.HideWhenFalse) continue;

                    var btn = _choiceButtons[visibleIdx];
                    if (btn != null)
                    {
                        btn.gameObject.SetActive(true);
                        btn.SetLabel($"[{visibleIdx + 1}] {choice.Text}");
                        btn.SetInteractable(lineComplete && available);
                    }
                    visibleIdx++;
                }
                for (int j = visibleIdx; j < _choiceButtons.Length; j++)
                {
                    if (_choiceButtons[j] != null) _choiceButtons[j].gameObject.SetActive(false);
                }

                BthUiUtils.SetText(_hintText, lineComplete
                    ? "Chọn bằng chuột hoặc phím số tương ứng."
                    : "Đọc hết lời thoại để mở lựa chọn.");
                if (_advanceButton != null)
                {
                    _advanceButton.gameObject.SetActive(!lineComplete);
                    if (!lineComplete) _advanceButton.SetLabel("Hiện hết lời [Space]");
                }
            }
            else
            {
                if (_choiceButtons != null)
                {
                    for (int j = 0; j < _choiceButtons.Length; j++)
                        if (_choiceButtons[j] != null) _choiceButtons[j].gameObject.SetActive(false);
                }
                BthUiUtils.SetText(_hintText, "Nhấp lời thoại hoặc nhấn [Space] / [Enter]");
                if (_advanceButton != null)
                {
                    _advanceButton.gameObject.SetActive(true);
                    _advanceButton.SetLabel(lineComplete ? "Tiếp tục [Space]" : "Hiện hết lời [Space]");
                }
            }
        }

        private void UpdateStageVisuals(CutsceneController cutscene, bool hasDialogue, float ground, string speaker)
        {
            var scene = cutscene.Scene;
            float elapsed = cutscene.Elapsed;
            var stageRect = _stageMaskRect != null ? _stageMaskRect : (RectTransform)transform;
            float stageW = Mathf.Max(UiW, stageRect != null ? stageRect.rect.width : UiW);
            float stageH = Mathf.Max(UiH, stageRect != null ? stageRect.rect.height : UiH);
            float scaleX = stageW / UiW;

            if (_backdropImage != null && _backdropRect != null)
            {
                var tex = cutscene.BackgroundTexture;
                _backdropImage.texture = tex;
                _backdropImage.enabled = tex != null;
                if (tex != null)
                {
                    float pan = Mathf.Sin(elapsed * 0.12f) * 7f;
                    if (scene.BackgroundResource == "Art/Menu/title_sanctuary")
                    {
                        _backdropImage.uvRect = new Rect(0.08f, 0.12f, 0.84f, 0.84f);
                        _backdropRect.anchoredPosition = new Vector2(-16f + pan, 8f);
                        _backdropRect.sizeDelta = new Vector2(stageW + 32f, stageH + 16f);
                    }
                    else
                    {
                        _backdropImage.uvRect = new Rect(0f, 0.065f, 1f, 0.935f);
                        float bgW = stageW + 32f;
                        float bgH = Mathf.Max(stageH + 140f, bgW * 0.68f);
                        float yPos = Mathf.Max(8f, bgH * 0.685f - ground);
                        _backdropRect.anchoredPosition = new Vector2(-16f + pan, yPos);
                        _backdropRect.sizeDelta = new Vector2(bgW, bgH);
                    }
                }
            }

            if (_atmosphereTint != null)
            {
                _atmosphereTint.color = new Color(0.02f, 0.03f, 0.04f, 0.14f);
            }

            bool isSanctuary = scene.BackgroundResource == "Art/Menu/title_sanctuary";
            bool showSanctuaryFloor = hasDialogue && isSanctuary;
            if (_floorTiles != null && _floorTiles.Length > 0)
            {
                var floorParent = _floorTiles[0] != null ? _floorTiles[0].transform.parent : null;
                if (floorParent != null && floorParent.gameObject.activeSelf != showSanctuaryFloor)
                    floorParent.gameObject.SetActive(showSanctuaryFloor);

                if (showSanctuaryFloor)
                {
                    float tileStep = (stageW + 64f) / _floorTiles.Length;
                    float tileW = Mathf.Ceil(tileStep) + 4f;
                    Color floorTint = new Color(0.66f, 0.66f, 0.62f, 1f);
                    for (int x = 0; x < _floorTiles.Length; x++)
                    {
                        var img = _floorTiles[x];
                        if (img == null) continue;
                        if (!img.gameObject.activeSelf) img.gameObject.SetActive(true);
                        img.sprite = ArtCatalog.GetTerrainSprite(TerrainId.Floor, "stage-5", x, 0);
                        img.color = floorTint;
                        img.rectTransform.anchoredPosition = new Vector2(x * tileStep - 32f, -(ground - 18f));
                        img.rectTransform.sizeDelta = new Vector2(tileW, 88f);
                    }
                }
            }

            if (_props != null)
            {
                for (int i = 0; i < _props.Length; i++)
                {
                    if (_props[i] != null && _props[i].gameObject.activeSelf)
                        _props[i].gameObject.SetActive(false);
                }
            }

            if (_groundShade != null)
            {
                if (_groundShade.gameObject.activeSelf != hasDialogue)
                    _groundShade.gameObject.SetActive(hasDialogue);
                if (hasDialogue)
                {
                    _groundShade.anchoredPosition = new Vector2(0f, -(ground + 48f));
                    _groundShade.sizeDelta = new Vector2(0f, Mathf.Max(260f, stageH - ground));
                }
            }

            if (_particles != null)
            {
                Color pColor = cutscene.GetAtmosphereColor(0.42f);
                for (int i = 0; i < _particles.Length; i++)
                {
                    if (_particles[i] == null) continue;
                    float x = Mathf.Repeat(i * 97f * scaleX + elapsed * (8f + i % 3 * 3f), stageW);
                    float y = 92f + Mathf.Repeat(i * 41f - elapsed * 9f, Mathf.Max(1f, ground - 110f));
                    _particles[i].anchoredPosition = new Vector2(x, -y);
                    if (_particleImages != null && i < _particleImages.Length && _particleImages[i] != null)
                    {
                        _particleImages[i].color = pColor;
                    }
                }
            }

            bool narration = speaker == DialogueCatalog.Narrator;
            if (_actors != null)
            {
                int count = cutscene.ActorCount;
                for (int i = 0; i < _actors.Length; i++)
                {
                    var slot = _actors[i];
                    if (slot.Root == null) continue;
                    bool active = i < count;
                    slot.Root.gameObject.SetActive(active);
                    if (!active) continue;

                    var rig = cutscene.GetActorSnapshot(i);
                    // Sheet Morbida xen tư thế niệm phép vào cả hàng Idle/Walk.
                    // Giữ frame đứng khi chờ và khi đi vào cảnh để tránh nháy giữa hai tư thế.
                    bool stillPose = rig.Cue.UnitId == UnitCatalog.PlagueWitchId &&
                                     (rig.Animation == UnitAnimState.Idle || rig.Animation == UnitAnimState.Walk);
                    var frames = ArtCatalog.GetUnitAnimFrames(rig.Cue.UnitId,
                        stillPose ? UnitAnimState.Idle : rig.Animation);
                    if (frames == null || frames.Length == 0)
                    {
                        slot.Root.gameObject.SetActive(false);
                        continue;
                    }

                    int frameIndex;
                    if (stillPose)
                        frameIndex = 0;
                    else if (rig.Animation == UnitAnimState.Death)
                        frameIndex = Mathf.Min(Mathf.FloorToInt(rig.Age * 7f), Mathf.Min(1, frames.Length - 1));
                    else if (rig.Animation == UnitAnimState.Attack)
                        frameIndex = Mathf.Min(Mathf.FloorToInt(rig.Age * 8f), frames.Length - 1);
                    else
                        frameIndex = Mathf.FloorToInt(elapsed * (rig.Animation == UnitAnimState.Walk ? 9f : 4.5f)) % frames.Length;

                    float size = 216f * rig.Cue.Scale;
                    bool weary = rig.Cue.Pose == DialoguePose.Weary;
                    float height = size * (weary ? 0.84f : 1f);
                    float bob = rig.Cue.Pose == DialoguePose.Fallen || weary ? 0f : Mathf.Sin(elapsed * 2.2f) * 2f;
                    float topY = ground - height * 0.85f + bob;
                    float actorX = rig.X * scaleX;

                    slot.Root.anchoredPosition = new Vector2(actorX - size * 0.5f, -topY);
                    slot.Root.sizeDelta = new Vector2(size, height);

                    bool speaking = speaker == rig.Cue.UnitId;
                    bool focus = narration || speaking;

                    if (slot.SpriteImage != null)
                    {
                        slot.SpriteImage.sprite = frames[frameIndex];
                        slot.SpriteImage.color = focus ? Color.white : new Color(0.68f, 0.71f, 0.71f, 1f);
                        slot.SpriteImage.rectTransform.localScale = new Vector3(rig.Cue.FacingLeft ? -1f : 1f, 1f, 1f);
                    }
                    if (slot.Shadow != null)
                    {
                        slot.Shadow.color = speaking
                            ? new Color(0.76f, 0.64f, 0.34f, 0.58f)
                            : new Color(0f, 0f, 0f, 0.55f);
                        slot.Shadow.rectTransform.anchoredPosition = new Vector2(0f, -(height * 0.85f - 4f));
                        slot.Shadow.rectTransform.sizeDelta = new Vector2(size * 0.48f, 11f);
                    }
                    if (slot.NameTagRoot != null)
                    {
                        slot.NameTagRoot.SetActive(speaking);
                        if (speaking && slot.NameTagText != null)
                        {
                            string actorName = CutsceneController.ResolveActorName(rig.Cue.UnitId);
                            BthUiUtils.SetText(slot.NameTagText, actorName);
                            slot.NameTagText.color = new Color(0.92f, 0.84f, 0.63f, 1f);
                            slot.NameTagText.fontSize = 16f;
                            slot.NameTagText.fontStyle = FontStyles.Bold;
                            if (slot.NameTagRoot.transform is RectTransform tagRect)
                            {
                                float width = Mathf.Ceil(Mathf.Clamp(slot.NameTagText.GetPreferredValues(actorName).x + 36f, 136f, 280f));
                                tagRect.sizeDelta = new Vector2(width, 38f);
                            }
                        }
                    }
                }
            }

            if (_vfxImage != null)
            {
                bool showVfx = !string.IsNullOrEmpty(scene.VfxId) && cutscene.NodeElapsed < 0.85f;
                Sprite[] vfxFrames = showVfx ? ArtCatalog.GetVfxFrames(scene.VfxId) : null;
                showVfx = showVfx && vfxFrames != null && vfxFrames.Length > 0;
                _vfxImage.gameObject.SetActive(showVfx);
                if (showVfx)
                {
                    float x = UiW * 0.5f;
                    for (int i = 0; i < cutscene.ActorCount; i++)
                    {
                        var rig = cutscene.GetActorSnapshot(i);
                        if (rig.Cue.UnitId == scene.VfxTargetId) { x = rig.X; break; }
                    }
                    int frame = Mathf.Min(Mathf.FloorToInt(cutscene.NodeElapsed / 0.85f * vfxFrames.Length), vfxFrames.Length - 1);
                    _vfxImage.sprite = vfxFrames[frame];
                    _vfxImage.rectTransform.anchoredPosition = new Vector2(x * scaleX - 130f, -(ground - 228f));
                }
            }
        }
    }
}
