using System;
using System.Collections.Generic;
using BTH.Content.Units;
using BTH.Core.Combat;
using BTH.Game;
using TMPro;
using UnityEngine;

namespace BTH.UI
{
    /// <summary>Màn hình Đối đầu trực diện Phase 2 (Duel) bằng uGUI.</summary>
    public sealed class DuelUguiView : MonoBehaviour
    {
        [Serializable]
        public struct DuelCardSlot
        {
            public GameObject Root;
            public TMP_Text TitleText;
            public TMP_Text DetailText;
            public UnityEngine.UI.Image BadgeImage;
            public TMP_Text BadgeText;
            public BthUiButton CastButton;
        }

        private static readonly Color BadgeWinColor = new Color(0.16f, 0.31f, 0.23f, 1f);
        private static readonly Color BadgeDrawColor = new Color(0.34f, 0.28f, 0.15f, 1f);
        private static readonly Color BadgeLoseColor = new Color(0.34f, 0.15f, 0.14f, 1f);
        private static readonly Color BadgeInfoColor = new Color(0.14f, 0.23f, 0.23f, 1f);

        [SerializeField] private BthUiTheme _theme;
        [SerializeField] private CanvasGroup _canvasGroup;
        [SerializeField] private UnityEngine.UI.RawImage _arenaBackdrop;

        [Header("Banner")]
        [SerializeField] private TMP_Text _bossHeaderText;
        [SerializeField] private TMP_Text _noticeText;
        [SerializeField] private BthUiButton _hintToggleBtn;
        [SerializeField] private BthUiButton _codexBtn;

        [Header("Combatants")]
        [SerializeField] private UnityEngine.UI.Image _playerSprite;
        [SerializeField] private UnityEngine.UI.Image _bossSprite;
        [SerializeField] private BthHealthMeter _playerHpMeter;
        [SerializeField] private BthHealthMeter _bossHpMeter;
        [SerializeField] private TMP_Text _knowledgeText;
        [SerializeField] private GameObject _playerStatusBadge;
        [SerializeField] private TMP_Text _playerStatusText;
        [SerializeField] private GameObject _bossStatusBadge;
        [SerializeField] private TMP_Text _bossStatusText;
        [SerializeField] private UnityEngine.UI.Image _vfxImage;
        [SerializeField] private GameObject _finisherBanner;
        [SerializeField] private TMP_Text _finisherBannerText;

        [Header("Hint & Clash Cards")]
        [SerializeField] private GameObject _hintStripRoot;
        [SerializeField] private TMP_Text _hintStripText;
        [SerializeField] private DuelCardSlot[] _cards;

        private GameBootstrap _bound;
        private readonly string[] _cardSkillIds = new string[4];
        private readonly List<string> _learnedCounterNames = new List<string>();

        public void Bind(GameBootstrap bootstrap)
        {
            if (bootstrap == null || _bound == bootstrap) return;
            _bound = bootstrap;

            if (_hintToggleBtn != null && _hintToggleBtn.Button != null)
            {
                _hintToggleBtn.Button.onClick.RemoveAllListeners();
                _hintToggleBtn.Button.onClick.AddListener(() => _bound.ToggleDuelHint());
            }
            if (_codexBtn != null && _codexBtn.Button != null)
            {
                _codexBtn.Button.onClick.RemoveAllListeners();
                _codexBtn.Button.onClick.AddListener(() => _bound.ToggleLearnedSkillsModal());
            }
            if (_cards != null)
            {
                for (int i = 0; i < _cards.Length; i++)
                {
                    int idx = i;
                    var btn = _cards[i].CastButton;
                    if (btn != null && btn.Button != null)
                    {
                        btn.Button.onClick.RemoveAllListeners();
                        btn.Button.onClick.AddListener(() => OnCardClicked(idx));
                    }
                }
            }
        }

        private void OnCardClicked(int index)
        {
            if (_bound == null || index < 0 || index >= _cardSkillIds.Length) return;
            _bound.ExecuteDuelSkill(_cardSkillIds[index]);
        }

        public void Refresh(GameBootstrap bootstrap)
        {
            if (bootstrap == null) return;
            Bind(bootstrap);

            var state = bootstrap.Session?.State;
            var duel = state?.Duel;
            var player = state?.Units?.Player;
            var boss = state?.Units?.Boss;

            bool shouldShow = bootstrap.ScreenState == AppScreenState.Playing &&
                              duel != null && duel.IsActive && player != null && boss != null &&
                              !bootstrap.HasActiveDialogue && !bootstrap.IsEndingBackdropActive;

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

            if (_arenaBackdrop != null)
            {
                _arenaBackdrop.texture = ArtCatalog.GetBackground(duel.Definition.BackgroundId);
            }

            string bossSkillName = duel.State.BossSkillId;
            if (bootstrap.Session.Skills.TryGet(duel.State.BossSkillId, out var bSkill))
            {
                bossSkillName = bSkill.DisplayName;
            }
            bool isBossSkillKnown = state.Knowledge.HasSeenBossSkill(duel.State.BossSkillId);

            if (_bossHeaderText != null)
            {
                BthUiUtils.SetText(_bossHeaderText, isBossSkillKnown
                    ? $"Vòng {duel.State.Round} · {bossSkillName} · Uy lực {duel.State.BossPower} · {duel.State.BossElement.Value}"
                    : $"Vòng {duel.State.Round} · Chiêu thức chưa giải mã (???)");
            }

            string defaultSubtitle = isBossSkillKnown
                ? "Chiêu Boss đã được giải mã! Tự phán đoán khắc chế hoặc bấm [Gợi ý] để xem cảnh báo Thắng/Hòa/Thua."
                : "Chiêu thức chưa từng gặp! Hãy tung 1 chiêu đối kháng để giải mã thông tin & lưu vào Chiêu đã học.";

            if (_noticeText != null)
            {
                BthUiUtils.SetText(_noticeText, string.IsNullOrEmpty(bootstrap.LastDuelRoundNotice)
                    ? defaultSubtitle
                    : bootstrap.LastDuelRoundNotice);
            }

            if (_hintToggleBtn != null)
            {
                _hintToggleBtn.SetLabel(bootstrap.ShowDuelHint ? "Gợi ý: Bật [H]" : "Gợi ý: Tắt [H]");
                _hintToggleBtn.SetPrimaryStyle(bootstrap.ShowDuelHint, _theme);
            }
            if (_codexBtn != null)
            {
                int knownCount = state.Knowledge?.KnownBossSkillCount ?? 0;
                _codexBtn.SetLabel($"Chiêu đã học ({knownCount})");
                _codexBtn.SetPrimaryStyle(bootstrap.ShowLearnedSkillsModal, _theme);
            }

            int frameIdx = Mathf.FloorToInt(Time.unscaledTime * 6f) % 4;
            UnitAnimState pAnimState = (bootstrap.DuelVfxTimer > 0f && bootstrap.DuelVfxOnBoss) ? UnitAnimState.Attack : UnitAnimState.Idle;
            UnitAnimState bAnimState = (bootstrap.DuelVfxTimer > 0f && !bootstrap.DuelVfxOnBoss) ? UnitAnimState.Attack : UnitAnimState.Idle;

            var pFrames = ArtCatalog.GetUnitAnimFrames(player.Definition.Id, player.IsAlive ? pAnimState : UnitAnimState.Death);
            var bFrames = ArtCatalog.GetUnitAnimFrames(boss.Definition.Id, boss.IsAlive ? bAnimState : UnitAnimState.Death);

            if (_playerSprite != null && pFrames != null && pFrames.Length > 0)
            {
                _playerSprite.sprite = pFrames[frameIdx % pFrames.Length];
            }
            if (_bossSprite != null && bFrames != null && bFrames.Length > 0)
            {
                _bossSprite.sprite = bFrames[frameIdx % bFrames.Length];
                float bossSize = boss.SizeX > 1 ? 210f : 196f;
                _bossSprite.rectTransform.sizeDelta = new Vector2(bossSize, bossSize);
            }

            if (_playerHpMeter != null && _theme != null)
            {
                _playerHpMeter.SetValue(player.Hp, player.MaxHp, _theme.PlayerHealth, $"HP {player.Hp} / {player.MaxHp}");
            }
            if (_bossHpMeter != null && _theme != null)
            {
                _bossHpMeter.SetValue(boss.Hp, boss.MaxHp, _theme.BossHealth, $"HP {boss.Hp} / {boss.MaxHp}");
            }
            if (_knowledgeText != null && state.Knowledge != null)
            {
                BthUiUtils.SetText(_knowledgeText, $"Vòng lặp: {state.Knowledge.Deaths}  |  Chiêu đã biết: {state.Knowledge.KnownBossSkillCount}");
            }

            string pStatus = GameBootstrap.FormatUnitStatusTags(player);
            if (_playerStatusBadge != null) _playerStatusBadge.SetActive(!string.IsNullOrEmpty(pStatus));
            if (_playerStatusText != null && !string.IsNullOrEmpty(pStatus)) BthUiUtils.SetText(_playerStatusText, pStatus.Trim(' ', '·'));

            string bStatus = GameBootstrap.FormatUnitStatusTags(boss);
            if (_bossStatusBadge != null) _bossStatusBadge.SetActive(!string.IsNullOrEmpty(bStatus));
            if (_bossStatusText != null && !string.IsNullOrEmpty(bStatus)) BthUiUtils.SetText(_bossStatusText, bStatus.Trim(' ', '·'));

            RefreshDuelVfx(bootstrap);
            RefreshHintStrip(bootstrap, duel, isBossSkillKnown);
            RefreshCards(bootstrap, duel, isBossSkillKnown);
        }

        private void RefreshDuelVfx(GameBootstrap bootstrap)
        {
            bool active = bootstrap.DuelVfxTimer > 0f;
            if (_vfxImage != null)
            {
                var frames = active ? ArtCatalog.GetVfxFrames(bootstrap.ActiveDuelVfxId) : null;
                bool showVfx = active && frames != null && frames.Length > 0;
                _vfxImage.gameObject.SetActive(showVfx);
                if (showVfx)
                {
                    float normalized = 1f - (bootstrap.DuelVfxTimer / 0.70f);
                    int hits = bootstrap.DuelFinisherHitsShown;
                    int idx = hits > 1
                        ? Mathf.FloorToInt(normalized * hits * frames.Length) % frames.Length
                        : Mathf.Clamp(Mathf.FloorToInt(normalized * frames.Length), 0, frames.Length - 1);
                    _vfxImage.sprite = frames[idx];
                    if (bootstrap.DuelVfxOnBoss && _bossSprite != null)
                    {
                        var targetRt = _bossSprite.rectTransform;
                        _vfxImage.rectTransform.anchorMin = targetRt.anchorMin;
                        _vfxImage.rectTransform.anchorMax = targetRt.anchorMax;
                        _vfxImage.rectTransform.pivot = targetRt.pivot;
                        _vfxImage.rectTransform.anchoredPosition = targetRt.anchoredPosition;
                        _vfxImage.rectTransform.sizeDelta = targetRt.sizeDelta;
                    }
                    else if (_playerSprite != null)
                    {
                        var targetRt = _playerSprite.rectTransform;
                        _vfxImage.rectTransform.anchorMin = targetRt.anchorMin;
                        _vfxImage.rectTransform.anchorMax = targetRt.anchorMax;
                        _vfxImage.rectTransform.pivot = targetRt.pivot;
                        _vfxImage.rectTransform.anchoredPosition = targetRt.anchoredPosition;
                        _vfxImage.rectTransform.sizeDelta = targetRt.sizeDelta;
                    }
                }
            }

            bool showFinisher = active && bootstrap.DuelVfxOnBoss && bootstrap.DuelFinisherHitsShown > 1;
            if (_finisherBanner != null) _finisherBanner.SetActive(showFinisher);
            if (showFinisher && _finisherBannerText != null)
            {
                float normalized = 1f - (bootstrap.DuelVfxTimer / 0.70f);
                int hits = bootstrap.DuelFinisherHitsShown;
                int currentHit = Mathf.Clamp(Mathf.FloorToInt(normalized * hits) + 1, 1, hits);
                string pips = new string('•', currentHit) + new string('·', hits - currentHit);
                BthUiUtils.SetText(_finisherBannerText, $"► KẾT LIỄU LIÊN HOÀN: {pips} ({currentHit}/{hits})");
            }
        }

        private void RefreshHintStrip(GameBootstrap bootstrap, IClashDuel duel, bool isBossSkillKnown)
        {
            if (_hintStripRoot != null) _hintStripRoot.SetActive(bootstrap.ShowDuelHint);
            if (!bootstrap.ShowDuelHint || _hintStripText == null) return;

            var knowledge = bootstrap.Session.State.Knowledge;
            if (!isBossSkillKnown)
            {
                BthUiUtils.SetText(_hintStripText, "Chiêu Boss chưa được giải mã (???). Clash một vòng để ghi nhớ tên, hệ và uy lực.");
                return;
            }

            var learnedCounters = knowledge.GetWonClashPlayerSkills(duel.State.BossSkillId);
            if (learnedCounters.Count > 0)
            {
                _learnedCounterNames.Clear();
                for (int i = 0; i < learnedCounters.Count; i++)
                {
                    _learnedCounterNames.Add(bootstrap.Session.Skills.TryGet(learnedCounters[i], out var sk) ? sk.DisplayName : learnedCounters[i]);
                }
                BthUiUtils.SetText(_hintStripText, $"Khắc chế đã học: {string.Join(", ", _learnedCounterNames)}");
            }
            else
            {
                BthUiUtils.SetText(_hintStripText, "Đã mở dự báo Thắng/Hòa/Thua. Thắng một vòng để lưu chiêu khắc chế vào sổ tay.");
            }
        }

        private void RefreshCards(GameBootstrap bootstrap, IClashDuel duel, bool isBossSkillKnown)
        {
            var options = duel.GetOptions();
            var knowledge = bootstrap.Session.State.Knowledge;
            if (_cards == null) return;

            for (int i = 0; i < _cards.Length; i++)
            {
                var slot = _cards[i];
                if (slot.Root == null) continue;
                bool active = i < options.Count;
                slot.Root.SetActive(active);
                if (!active) continue;

                var opt = options[i];
                if (i < _cardSkillIds.Length) _cardSkillIds[i] = opt.SkillId;

                if (slot.TitleText != null) BthUiUtils.SetText(slot.TitleText, $"[{i + 1}] {opt.DisplayName}");

                int basePower = opt.Prediction.PlayerPower - opt.Prediction.Bonus;
                string skillElement = bootstrap.Session.Skills.TryGet(opt.SkillId, out var pSkill)
                    ? pSkill.Element.Value
                    : "Physical";

                Color badgeColor = BadgeInfoColor;
                string detail;
                string badgeText;

                if (!isBossSkillKnown)
                {
                    detail = $"Hệ: {skillElement}  |  Uy lực gốc: {basePower}\n(Chiêu Boss chưa giải mã: ??? — Clash 1 lần để mở thông tin)";
                    badgeText = bootstrap.ShowDuelHint
                        ? "[?] CHƯA GIẢI MÃ — CLASH 1 LẦN ĐỂ MỞ GỢI Ý"
                        : "[?] CHIÊU BOSS BÍ ẨN (???) — CLASH ĐỂ GIẢI MÃ";
                }
                else if (bootstrap.ShowDuelHint)
                {
                    string bonusSign = opt.Prediction.Bonus >= 0 ? $"+{opt.Prediction.Bonus}" : opt.Prediction.Bonus.ToString();
                    detail = $"Hệ: {skillElement}  |  Uy lực gốc: {basePower}  ({bonusSign} khắc chế)\n→ TỔNG UY LỰC: {opt.Prediction.PlayerPower}  (so với Boss {opt.Prediction.BossPower})";
                    badgeColor = opt.Prediction.Result == ClashResult.Win
                        ? BadgeWinColor
                        : (opt.Prediction.Result == ClashResult.Draw ? BadgeDrawColor : BadgeLoseColor);
                    bool learnedWin = knowledge.HasWonClash(duel.State.BossSkillId, opt.SkillId);
                    string winLabel = learnedWin ? "► ĐÃ HỌC KHẮC CHẾ" : "DỰ BÁO: THẮNG";
                    badgeText = opt.Prediction.Result == ClashResult.Win
                        ? $"{winLabel} (+{duel.Definition.FinisherCount} ĐÒN KẾT LIỄU)"
                        : (opt.Prediction.Result == ClashResult.Draw
                            ? "DỰ BÁO: HÒA (MỖI BÊN −10%)"
                            : "DỰ BÁO: THUA (ĂN ĐÒN BOSS)");
                }
                else
                {
                    detail = $"Hệ: {skillElement}  |  Uy lực gốc: {basePower}\n(Chiêu Boss đã học: Uy lực {duel.State.BossPower} | Hệ {duel.State.BossElement.Value})";
                    if (knowledge.HasWonClash(duel.State.BossSkillId, opt.SkillId))
                    {
                        badgeColor = BadgeWinColor;
                        badgeText = "► KÝ ỨC ĐÃ HỌC: ĐÃ TỪNG KHẮC CHẾ THÀNH CÔNG";
                    }
                    else
                    {
                        badgeText = "[Ẩn] ẨN DỰ BÁO — Bấm [Gợi ý] để xem Thắng/Thua";
                    }
                }

                if (slot.DetailText != null) BthUiUtils.SetText(slot.DetailText, detail);
                if (slot.BadgeImage != null) slot.BadgeImage.color = badgeColor;
                if (slot.BadgeText != null) BthUiUtils.SetText(slot.BadgeText, badgeText);
                if (slot.CastButton != null) slot.CastButton.SetLabel($"Tung chiêu [{i + 1}]");
            }
        }
    }
}
