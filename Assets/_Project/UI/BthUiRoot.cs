using BTH.Game;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace BTH.UI
{
    /// <summary>Gốc điều phối toàn bộ hệ thống uGUI và đồng bộ trạng thái với GameBootstrap.</summary>
    public sealed class BthUiRoot : MonoBehaviour
    {
        [Header("Layers")]
        [SerializeField] private RectTransform _screenLayer;
        [SerializeField] private RectTransform _hudLayer;
        [SerializeField] private RectTransform _cutsceneLayer;
        [SerializeField] private RectTransform _modalLayer;
        [SerializeField] private RectTransform _transitionLayer;

        [Header("Views")]
        [SerializeField] private MainMenuUguiView _mainMenuView;
        [SerializeField] private CutsceneUguiView _cutsceneView;
        [SerializeField] private BattleHudUguiView _battleHudView;
        [SerializeField] private DuelUguiView _duelView;
        [SerializeField] private Phase2TransitionUguiView _transitionView;
        [SerializeField] private ModalsUguiController _modalsController;

        private GameBootstrap _bootstrap;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoAttach()
        {
            if (FindAnyObjectByType<BthUiRoot>() != null) return;
            var prefab = Resources.Load<GameObject>("UI/UIRoot");
            if (prefab == null) return;
            var instance = Instantiate(prefab);
            instance.name = "BTH_UIRoot";
        }

        private void Awake()
        {
            EnsureEventSystem();
        }

        private void Start()
        {
            SyncWithBootstrap();
        }

        private void Update()
        {
            SyncWithBootstrap();
        }

        private void SyncWithBootstrap()
        {
            if (_bootstrap == null)
            {
                _bootstrap = FindAnyObjectByType<GameBootstrap>();
                if (_bootstrap == null) return;
            }

            _mainMenuView?.Refresh(_bootstrap, Time.unscaledTime);
            _cutsceneView?.Refresh(_bootstrap);
            _battleHudView?.Refresh(_bootstrap);
            _duelView?.Refresh(_bootstrap);
            _transitionView?.Refresh(_bootstrap);
            _modalsController?.Refresh(_bootstrap);
        }

        private static void EnsureEventSystem()
        {
            var existing = FindAnyObjectByType<EventSystem>();
            if (existing == null)
            {
                var go = new GameObject("EventSystem");
                existing = go.AddComponent<EventSystem>();
                go.AddComponent<InputSystemUIInputModule>();
                return;
            }

            if (existing.GetComponent<InputSystemUIInputModule>() == null)
            {
                var legacy = existing.GetComponent<StandaloneInputModule>();
                if (legacy != null) Destroy(legacy);
                existing.gameObject.AddComponent<InputSystemUIInputModule>();
            }
        }
    }
}
