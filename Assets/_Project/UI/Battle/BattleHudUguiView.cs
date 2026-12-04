using System.Collections.Generic;
using BTH.Content.Terrain;
using BTH.Core.Grid;
using BTH.Core.Turn;
using BTH.Core.Units;
using BTH.Game;
using TMPro;
using UnityEngine;

namespace BTH.UI
{
    /// <summary>HUD chiến đấu Phase 1 & thanh TopBar chung cho Phase 1 / Duel.</summary>
    public sealed class BattleHudUguiView : MonoBehaviour
    {
        private static readonly string[] StageIds = { "stage-1", "stage-2", "stage-3", "stage-4", "stage-5" };
        private readonly Vector3[] _slotCorners = new Vector3[4];

        [SerializeField] private BthUiTheme _theme;
        [SerializeField] private CanvasGroup _canvasGroup;
        [SerializeField] private GameObject _boardBackingRoot;
        [SerializeField] private RectTransform _boardViewportSlot;
        [SerializeField] private RectTransform _topBarRect;
        [SerializeField] private GameObject _leftHudRoot;
        [SerializeField] private GameObject _combatLogRoot;

        [Header("Top Bar")]
        [SerializeField] private TMP_Text _stageTitleText;
        [SerializeField] private GameObject _devStageBarRoot;
        [SerializeField] private BthUiButton[] _devStageButtons;
        [SerializeField] private BthUiButton _codexBtn;
        [SerializeField] private BthUiButton _rewindBtn;
        [SerializeField] private BthUiButton _retryBtn;
        [SerializeField] private BthUiButton _settingsBtn;
        [SerializeField] private BthUiButton _pauseBtn;
        [SerializeField] private BthUiButton _infoBtn;
        [SerializeField] private GameObject _bossInfoRoot;
        [SerializeField] private UnityEngine.UI.RawImage _bossPortrait;
        [SerializeField] private TMP_Text _bossNameText;
        [SerializeField] private BthHealthMeter _bossHpMeter;
        [SerializeField] private TMP_Text _bossThresholdNote;
        [SerializeField] private TMP_Text _phaseKickerText;
        [SerializeField] private TMP_Text _bannerNoticeText;

        [Header("Player Card")]
        [SerializeField] private UnityEngine.UI.RawImage _playerPortrait;
        [SerializeField] private TMP_Text _playerStatsText;
        [SerializeField] private BthHealthMeter _playerHpMeter;
        [SerializeField] private TMP_Text _apText;
        [SerializeField] private UnityEngine.UI.Image[] _apPips;
        [SerializeField] private TMP_Text _turnText;
        [SerializeField] private TMP_Text _turnPhaseText;
        [SerializeField] private TMP_Text _playerStatusText;

        [Header("Commands Panel")]
        [SerializeField] private BthCommandButton _moveBtn;
        [SerializeField] private BthCommandButton _attackBtn;
        [SerializeField] private BthCommandButton _skill1Btn;
        [SerializeField] private BthCommandButton _skill2Btn;
        [SerializeField] private BthCommandButton _skill3Btn;
        [SerializeField] private BthCommandButton _guardBtn;
        [SerializeField] private BthCommandButton _cmdRewindBtn;
        [SerializeField] private BthCommandButton _endTurnBtn;

        [Header("Tactical Info & Combat Log")]
        [SerializeField] private BthUiButton _infoDetailBtn;
        [SerializeField] private TMP_Text _tacticalTitleText;
        [SerializeField] private TMP_Text _tacticalBodyText;
        [SerializeField] private TMP_Text _bossNextSkillText;
        [SerializeField] private TMP_Text _knowledgeFooterText;
        [SerializeField] private BthUiButton _openLogBtn;
        [SerializeField] private TMP_Text _logLine1;
        [SerializeField] private TMP_Text _logLine2;

        [Header("Board World Overlays")]
        [SerializeField] private RectTransform _worldLabelsRoot;
        [SerializeField] private GameObject _tileTagPrefab;
        [SerializeField] private GameObject _unitHpPrefab;
        [SerializeField] private GameObject _popupPrefab;

        private readonly List<BthWorldOverlayItem> _tagPool = new List<BthWorldOverlayItem>();
        private readonly List<BthWorldOverlayItem> _unitHpPool = new List<BthWorldOverlayItem>();
        private readonly List<BthWorldOverlayItem> _popupPool = new List<BthWorldOverlayItem>();

        private GameBootstrap _bound;
        private int _lastTopBarKnown = -1;
        private string _lastCurrentStage;

        public void Bind(GameBootstrap bootstrap)
        {
            if (bootstrap == null || _bound == bootstrap) return;
            _bound = bootstrap;

            if (_devStageButtons != null)
            {
                for (int i = 0; i < _devStageButtons.Length && i < StageIds.Length; i++)
                {
                    string sid = StageIds[i];
                    Wire(_devStageButtons[i], () => _bound.LoadStage(sid, playIntro: true));
                }
            }

            Wire(_codexBtn, () => _bound.ToggleLearnedSkillsModal());
            Wire(_rewindBtn, () => _bound.ExecuteRewind());
            Wire(_retryBtn, () => _bound.LoadStage(_bound.CurrentStageId, playIntro: false));
            Wire(_settingsBtn, () => _bound.OpenSettingsModal());
            Wire(_pauseBtn, () => _bound.TogglePause());
            Wire(_infoBtn, () => _bound.OpenBattleInfo(0));
            Wire(_infoDetailBtn, () => _bound.OpenBattleInfo(1));
            Wire(_openLogBtn, () => _bound.OpenBattleInfo(2));

            Wire(_moveBtn, () => _bound.SetCommandMode(PlayerCommandMode.Move));
            Wire(_attackBtn, () => _bound.SetCommandMode(PlayerCommandMode.Attack));
            Wire(_skill1Btn, () => _bound.SetCommandMode(PlayerCommandMode.Skill1));
            Wire(_skill2Btn, () => _bound.SetCommandMode(PlayerCommandMode.Skill2));
            Wire(_skill3Btn, () => _bound.SetCommandMode(PlayerCommandMode.Skill3));
            Wire(_guardBtn, () => _bound.ExecuteGuard());
            Wire(_cmdRewindBtn, () => _bound.ExecuteRewind());
            Wire(_endTurnBtn, () => _bound.ExecuteEndTurn());
        }

        public void Refresh(GameBootstrap bootstrap)
        {
            if (bootstrap == null) return;
            Bind(bootstrap);

            var state = bootstrap.Session?.State;
            bool shouldShow = bootstrap.ScreenState == AppScreenState.Playing &&
                              state != null &&
                              !bootstrap.HasActiveDialogue &&
                              !bootstrap.IsEndingBackdropActive;

            if (gameObject.activeSelf != shouldShow)
            {
                gameObject.SetActive(shouldShow);
            }
            if (!shouldShow) return;

            if (_canvasGroup != null)
            {
                bool interactive = !bootstrap.IsTransitioning && !bootstrap.HasOverlayModal && !state.IsOver;
                _canvasGroup.interactable = interactive;
                _canvasGroup.blocksRaycasts = interactive;
            }

            bool inDuel = state.Duel.IsActive;
            if (_boardBackingRoot != null) _boardBackingRoot.SetActive(!inDuel);
            if (_leftHudRoot != null) _leftHudRoot.SetActive(!inDuel);
            if (_combatLogRoot != null) _combatLogRoot.SetActive(!inDuel);
            if (_worldLabelsRoot != null) _worldLabelsRoot.gameObject.SetActive(!inDuel);

            if (!inDuel)
            {
                SyncBoardCameraViewport(bootstrap);
            }

            RefreshTopBar(bootstrap, inDuel);

            if (!inDuel)
            {
                RefreshLeftHud(bootstrap);
                RefreshCombatLog(bootstrap);
                RefreshWorldOverlays(bootstrap);
            }
        }

        private void SyncBoardCameraViewport(GameBootstrap bootstrap)
        {
            if (_boardViewportSlot == null || Screen.width <= 0 || Screen.height <= 0) return;
            _boardViewportSlot.GetWorldCorners(_slotCorners);
            // Screen Space - Overlay: world corners already lie in screen pixel coordinates.
            float x = _slotCorners[0].x / Screen.width;
            float y = _slotCorners[0].y / Screen.height;
            float w = (_slotCorners[2].x - _slotCorners[0].x) / Screen.width;
            float h = (_slotCorners[2].y - _slotCorners[0].y) / Screen.height;
            bootstrap.SetBoardViewportNormalizedRect(new Rect(x, y, w, h));
        }

        private void RefreshTopBar(GameBootstrap bootstrap, bool inDuel)
        {
            var state = bootstrap.Session.State;
            if (_topBarRect != null)
            {
                float targetLeft = inDuel ? 12f : 308f;
                if (!Mathf.Approximately(_topBarRect.offsetMin.x, targetLeft))
                {
                    _topBarRect.offsetMin = new Vector2(targetLeft, -116f);
                    _topBarRect.offsetMax = new Vector2(-12f, -12f);
                }
            }

            bool showDev = bootstrap.Options.ShowDevStageBar;
            if (_devStageBarRoot != null) _devStageBarRoot.SetActive(showDev);
            if (_stageTitleText != null)
            {
                _stageTitleText.gameObject.SetActive(!showDev);
                if (!showDev) BthUiUtils.SetText(_stageTitleText, state.Stage.DisplayName);
            }
            if (showDev && _devStageButtons != null && _lastCurrentStage != bootstrap.CurrentStageId)
            {
                _lastCurrentStage = bootstrap.CurrentStageId;
                for (int i = 0; i < _devStageButtons.Length && i < StageIds.Length; i++)
                {
                    if (_devStageButtons[i] != null)
                    {
                        _devStageButtons[i].SetPrimaryStyle(bootstrap.CurrentStageId == StageIds[i], _theme);
                    }
                }
            }

            int known = state.Knowledge?.KnownBossSkillCount ?? 0;
            if (_codexBtn != null && _lastTopBarKnown != known)
            {
                _lastTopBarKnown = known;
                _codexBtn.SetLabel($"Chiêu ({known})");
            }
            if (_rewindBtn != null)
            {
                _rewindBtn.SetInteractable(state.Snapshots.CanRewind);
            }

            var boss = state.Units.Boss;
            if (_bossInfoRoot != null) _bossInfoRoot.SetActive(boss != null);
            if (boss != null)
            {
                if (_bossPortrait != null) _bossPortrait.texture = ArtCatalog.GetPortrait(boss.Definition.PortraitId);
                BthUiUtils.SetText(_bossNameText, boss.Definition.DisplayName);
                if (_bossHpMeter != null && _theme != null)
                {
                    _bossHpMeter.SetValue(boss.Hp, boss.MaxHp, _theme.BossHealth,
                        $"{boss.Hp} / {boss.MaxHp} HP", inDuel ? -1f : state.Rules.Phase2Threshold);
                }
                if (_bossThresholdNote != null) _bossThresholdNote.gameObject.SetActive(!inDuel);
            }

            BthUiUtils.SetText(_phaseKickerText, inDuel
                ? $"DUEL · VÒNG {state.Duel.State.Round}"
                : $"BÀN CỜ · LƯỢT {state.Turn.TurnIndex}/{state.Stage.TurnLimit}");
            string bannerText;
            if (inDuel)
            {
                bannerText = string.IsNullOrEmpty(bootstrap.LastDuelRoundNotice)
                    ? "Duel 1v1 đang diễn ra — Chọn chiêu đối kháng hoặc nhấn [H] để xem gợi ý."
                    : bootstrap.LastDuelRoundNotice;
            }
            else
            {
                bannerText = bootstrap.EnemyBeatTimer > 0f
                    ? "Boss vừa thực thi đòn đánh. Hãy quan sát địa hình và telegraph tiếp theo."
                    : bootstrap.CombatBannerText;
            }
            BthUiUtils.SetText(_bannerNoticeText, bannerText);
        }

        private void RefreshLeftHud(GameBootstrap bootstrap)
        {
            var state = bootstrap.Session.State;
            var player = state.Units.Player;

            if (_playerPortrait != null) _playerPortrait.texture = ArtCatalog.GetPortrait("wanderer");
            if (player != null)
            {
                BthUiUtils.SetText(_playerStatsText, $"ATK {player.Definition.Attack}  ·  Giáp {player.Definition.Armor}");
                if (_playerHpMeter != null && _theme != null)
                {
                    _playerHpMeter.SetValue(player.Hp, player.MaxHp, _theme.PlayerHealth, $"{player.Hp} / {player.MaxHp}");
                }
                BthUiUtils.SetText(_apText, $"AP  {player.ActionPoints} / {state.Rules.ApPerTurn}");
                if (_apPips != null && _theme != null)
                {
                    for (int i = 0; i < _apPips.Length; i++)
                    {
                        var pip = _apPips[i];
                        if (pip == null) continue;
                        bool visible = i < state.Rules.ApPerTurn;
                        pip.gameObject.SetActive(visible);
                        if (visible)
                        {
                            pip.color = i < player.ActionPoints ? _theme.Gold : new Color(0.15f, 0.20f, 0.18f, 1f);
                        }
                    }
                }
            }

            BthUiUtils.SetText(_turnText, $"Lượt {state.Turn.TurnIndex} / {state.Stage.TurnLimit}");
            string phaseLabel = state.IsOver ? "Kết thúc trận"
                : (state.Turn.Phase == TurnPhase.Player ? "Đến lượt bạn" : "Boss hành động");
            BthUiUtils.SetText(_turnPhaseText, phaseLabel);
            BthUiUtils.SetText(_playerStatusText, GameBootstrap.FormatStatusSummary(player));

            bool turn = state.Turn.Phase == TurnPhase.Player && !state.IsOver && player != null && !player.IsStaggered;
            bool move = turn && !player.HasMovedThisTurn && !player.IsRooted && state.Turn.CanSpend(player.Id, 1);
            bool act = turn && !player.HasActedThisTurn && state.Turn.CanSpend(player.Id, 1);
            var mode = bootstrap.CommandMode;
            int burst = player?.GetCooldown("necrotic-burst") ?? 0;
            int step = player?.GetCooldown("temporal-step") ?? 0;

            _moveBtn?.Configure("Di chuyển", "[G]", mode == PlayerCommandMode.Move, move, player?.HasMovedThisTurn == true ? "Đã đi" : "");
            _attackBtn?.Configure("Chém thường", "[S]", mode == PlayerCommandMode.Attack, act);
            _skill1Btn?.Configure("Trảm Tốc", "[1]", mode == PlayerCommandMode.Skill1, act);
            _skill2Btn?.Configure("Bùng Nổ Hoại Tử", "[2]", mode == PlayerCommandMode.Skill2, act && burst == 0, burst > 0 ? $"{burst}T" : "");
            _skill3Btn?.Configure("Bước Nhảy Thời Gian", "[E]", mode == PlayerCommandMode.Skill3, act && step == 0, step > 0 ? $"{step}T" : "");
            _guardBtn?.Configure("Hộ Kiếm", "[D]", false, act);
            _cmdRewindBtn?.Configure("Tua ngược", "[R]", false, state.Snapshots.CanRewind);
            _endTurnBtn?.Configure("Kết thúc lượt", "[Space]", true, state.Turn.Phase == TurnPhase.Player && !state.IsOver);

            var info = bootstrap.GetTacticalInformation();
            BthUiUtils.SetText(_tacticalTitleText, info.Title);
            BthUiUtils.SetText(_tacticalBodyText, info.Body);

            string nextSkill = "Quan sát vùng telegraph trên bàn cờ.";
            var boss = state.Units.Boss;
            if (!state.IsOver && boss != null && state.Telegraph.TryGet(boss.Id, out var intent) &&
                bootstrap.Session.Skills.TryGet(intent.SkillId, out var skill))
            {
                nextSkill = state.Knowledge.HasSeenBossSkill(skill.Id) ? skill.DisplayName : "??? · Chiêu chưa giải mã";
            }
            BthUiUtils.SetText(_bossNextSkillText, nextSkill);
            BthUiUtils.SetText(_knowledgeFooterText, $"Vòng lặp {state.Knowledge.Deaths}   ·   {state.Knowledge.KnownBossSkillCount} chiêu đã biết");
        }

        private void RefreshCombatLog(GameBootstrap bootstrap)
        {
            var log = bootstrap.CombatLog;
            BthUiUtils.SetText(_logLine1, log.Count == 0 ? "Hành trình đang chờ bước chân tiếp theo."
                : (log.Count >= 2 ? log[log.Count - 2] : log[0]));
            BthUiUtils.SetText(_logLine2, log.Count >= 2 ? log[log.Count - 1] : string.Empty);
        }

        private void RefreshWorldOverlays(GameBootstrap bootstrap)
        {
            var cam = bootstrap.MainCamera;
            if (cam == null || _worldLabelsRoot == null) return;

            var state = bootstrap.Session.State;
            int tagUsed = 0;
            for (int y = 0; y < state.Grid.Height; y++)
            {
                for (int x = 0; x < state.Grid.Width; x++)
                {
                    var coord = new GridCoord(x, y);
                    var cell = state.Grid.Get(coord);
                    string label = null;
                    Color accent = Color.white;
                    float width = 38f;
                    if (cell.TurnsUntilCollapse > 0)
                    {
                        label = $"{cell.TurnsUntilCollapse}T";
                        accent = _theme.Gold;
                        width = 38f;
                    }
                    else if (cell.Terrain == TerrainId.Chest)
                    {
                        label = "Rương";
                        accent = _theme.Gold;
                        width = 48f;
                    }
                    else if (cell.IsHazard)
                    {
                        label = $"−{cell.HazardDamagePerTurn} HP";
                        accent = _theme.BossHealth;
                        width = 48f;
                    }
                    if (label == null) continue;

                    if (TryWorldToOverlayPos(cam, GameBootstrap.GridCoordToWorld(coord), out var local))
                    {
                        var item = RentOverlayItem(_tagPool, _tileTagPrefab, tagUsed++);
                        item.Rect.anchoredPosition = local + new Vector2(0f, -17f);
                        item.Rect.sizeDelta = new Vector2(width, 18f);
                        item.SetTag(label, accent);
                    }
                }
            }
            HideUnused(_tagPool, tagUsed);

            int hpUsed = 0;
            foreach (var unit in state.Units.All)
            {
                if (!bootstrap.TryGetUnitWorldPosition(unit.Id, out var pos)) continue;
                Vector3 top = pos + new Vector3(0f, unit.SizeX > 1 ? 1.32f : 0.72f, 0f);
                if (TryWorldToOverlayPos(cam, top, out var local))
                {
                    var item = RentOverlayItem(_unitHpPool, _unitHpPrefab, hpUsed++);
                    item.Rect.anchoredPosition = local + new Vector2(0f, 12f);
                    Color col = unit.Faction == UnitFaction.Player ? _theme.PlayerHealth : _theme.BossHealth;
                    item.SetUnitHealth(unit.Hp, unit.MaxHp, col);
                }
            }
            HideUnused(_unitHpPool, hpUsed);

            int popUsed = 0;
            if (bootstrap.VfxManager != null)
            {
                foreach (var popup in bootstrap.VfxManager.ActivePopups)
                {
                    if (TryWorldToOverlayPos(cam, popup.WorldPos, out var local))
                    {
                        var item = RentOverlayItem(_popupPool, _popupPrefab, popUsed++);
                        item.Rect.anchoredPosition = local;
                        item.SetPopup(popup.Text, popup.Color);
                    }
                }
            }
            HideUnused(_popupPool, popUsed);
        }

        private bool TryWorldToOverlayPos(Camera cam, Vector3 worldPos, out Vector2 localPos)
        {
            Vector3 screen = cam.WorldToScreenPoint(worldPos);
            if (screen.z < 0f)
            {
                localPos = Vector2.zero;
                return false;
            }
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(_worldLabelsRoot, screen, null, out localPos);
        }

        private BthWorldOverlayItem RentOverlayItem(List<BthWorldOverlayItem> pool, GameObject prefab, int index)
        {
            while (pool.Count <= index)
            {
                var go = Instantiate(prefab, _worldLabelsRoot);
                pool.Add(go.GetComponent<BthWorldOverlayItem>());
            }
            var item = pool[index];
            if (!item.gameObject.activeSelf) item.gameObject.SetActive(true);
            return item;
        }

        private static void HideUnused(List<BthWorldOverlayItem> pool, int usedCount)
        {
            for (int i = usedCount; i < pool.Count; i++)
            {
                if (pool[i] != null && pool[i].gameObject.activeSelf)
                {
                    pool[i].gameObject.SetActive(false);
                }
            }
        }

        private static void Wire(BthUiButton btn, System.Action action)
        {
            if (btn == null || btn.Button == null) return;
            btn.Button.onClick.RemoveAllListeners();
            btn.Button.onClick.AddListener(() => action());
        }

        private static void Wire(BthCommandButton btn, System.Action action)
        {
            if (btn == null || btn.Button == null) return;
            btn.Button.onClick.RemoveAllListeners();
            btn.Button.onClick.AddListener(() => action());
        }
    }
}
