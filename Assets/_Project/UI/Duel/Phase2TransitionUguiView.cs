using BTH.Game;
using UnityEngine;

namespace BTH.UI
{
    /// <summary>Màn chuyển pha mượt sang Phase 2 Duel bằng CanvasGroup.</summary>
    public sealed class Phase2TransitionUguiView : MonoBehaviour
    {
        [SerializeField] private BthUiTheme _theme;
        [SerializeField] private CanvasGroup _canvasGroup;
        [SerializeField] private BthHealthMeter _progressBar;

        public void Refresh(GameBootstrap bootstrap)
        {
            if (bootstrap == null) return;
            bool show = bootstrap.ScreenState == AppScreenState.Playing && bootstrap.IsTransitioning;
            if (gameObject.activeSelf != show)
            {
                gameObject.SetActive(show);
            }
            if (!show) return;

            float progress = bootstrap.TransitionProgress;
            float alpha = Mathf.Sin(progress * Mathf.PI);
            if (_canvasGroup != null) _canvasGroup.alpha = alpha;
            if (_progressBar != null && _theme != null)
            {
                _progressBar.SetValue(Mathf.RoundToInt(progress * 100f), 100, _theme.Gold);
            }
        }
    }
}
