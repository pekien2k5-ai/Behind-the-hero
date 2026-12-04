using System;
using BTH.Game;
using UnityEngine;

namespace BTH.UI
{
    /// <summary>Màn hình chính uGUI thay thế phần vẽ IMGUI trong MainMenuView.</summary>
    public sealed class MainMenuUguiView : MonoBehaviour
    {
        [SerializeField] private BthUiTheme _theme;
        [SerializeField] private CanvasGroup _canvasGroup;
        [SerializeField] private RectTransform _backdropRect;
        [SerializeField] private RectTransform[] _motes;

        [Header("Menu Buttons")]
        [SerializeField] private BthUiButton _continueButton;
        [SerializeField] private BthUiButton _startButton;
        [SerializeField] private BthUiButton _stageSelectButton;
        [SerializeField] private BthUiButton _codexButton;
        [SerializeField] private BthUiButton _settingsButton;
        [SerializeField] private BthUiButton _loreButton;
        [SerializeField] private BthUiButton _tutorialButton;
        [SerializeField] private BthUiButton _creditsButton;
        [SerializeField] private BthUiButton _quitButton;

        private GameBootstrap _boundBootstrap;
        private int _lastKnownSkills = -1;

        public void Bind(GameBootstrap bootstrap)
        {
            if (bootstrap == null || _boundBootstrap == bootstrap) return;
            _boundBootstrap = bootstrap;

            Wire(_continueButton, () => _boundBootstrap.ResumeActiveRunFromMenu());
            Wire(_startButton, () => _boundBootstrap.StartNewGame());
            Wire(_stageSelectButton, () => _boundBootstrap.OpenStageSelectModal());
            Wire(_codexButton, () => _boundBootstrap.ToggleLearnedSkillsModal());
            Wire(_settingsButton, () => _boundBootstrap.OpenSettingsModal());
            Wire(_loreButton, () => _boundBootstrap.ToggleLoreModal());
            Wire(_tutorialButton, () => _boundBootstrap.ToggleTutorialModal());
            Wire(_creditsButton, () => _boundBootstrap.ToggleCreditsModal());
            Wire(_quitButton, () => _boundBootstrap.RequestQuitGame());
        }

        public void Refresh(GameBootstrap bootstrap, float unscaledTime)
        {
            if (bootstrap == null) return;
            Bind(bootstrap);

            bool shouldShow = bootstrap.ScreenState == AppScreenState.MainMenu;
            if (gameObject.activeSelf != shouldShow)
            {
                gameObject.SetActive(shouldShow);
            }
            if (!shouldShow) return;

            bool blockedByModal = bootstrap.HasAnyMenuModal;
            if (_canvasGroup != null)
            {
                _canvasGroup.interactable = !blockedByModal;
                _canvasGroup.blocksRaycasts = !blockedByModal;
            }

            bool hasActiveRun = bootstrap.HasActiveRun;
            if (_continueButton != null && _continueButton.gameObject.activeSelf != hasActiveRun)
            {
                _continueButton.gameObject.SetActive(hasActiveRun);
            }

            if (_startButton != null)
            {
                _startButton.SetLabel(hasActiveRun ? "Hành trình mới" : "Bắt đầu hành trình");
                _startButton.SetPrimaryStyle(!hasActiveRun, _theme);
            }

            int knownCount = bootstrap.Session?.Knowledge?.KnownBossSkillCount ?? 0;
            if (_codexButton != null && _lastKnownSkills != knownCount)
            {
                _lastKnownSkills = knownCount;
                _codexButton.SetLabel($"Chiêu đã học ({knownCount})");
            }

            if (Application.isPlaying)
            {
                AnimateAtmosphere(unscaledTime);
            }
        }

        private void AnimateAtmosphere(float time)
        {
            if (_backdropRect != null)
            {
                float drift = Mathf.Sin(time * 0.09f) * 3f;
                _backdropRect.anchoredPosition = new Vector2(drift, 0f);
            }

            if (_motes == null) return;
            for (int i = 0; i < _motes.Length; i++)
            {
                var mote = _motes[i];
                if (mote == null) continue;
                float x = 720f + i * 67f + Mathf.Sin(time * 0.12f + i) * 8f;
                float yTopDown = 630f - Mathf.Repeat(i * 81f + time * 3f, 370f);
                mote.anchoredPosition = new Vector2(x, -yTopDown);
            }
        }

        private static void Wire(BthUiButton button, Action action)
        {
            if (button == null || button.Button == null) return;
            button.Button.onClick.RemoveAllListeners();
            button.Button.onClick.AddListener(() => action());
        }
    }
}
