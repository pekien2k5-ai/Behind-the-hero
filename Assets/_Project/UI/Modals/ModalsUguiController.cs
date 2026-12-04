using System;
using System.Collections.Generic;
using BTH.Content;
using BTH.Content.Dialogues;
using BTH.Content.Stages;
using BTH.Content.Units;
using BTH.Core.Run;
using BTH.Core.Units;
using BTH.Game;
using TMPro;
using UnityEngine;

namespace BTH.UI
{
    /// <summary>Điều phối toàn bộ 9 cửa sổ Modal và bảng kết quả của trò chơi bằng uGUI.</summary>
    public sealed class ModalsUguiController : MonoBehaviour
    {
        [SerializeField] private BthUiTheme _theme;
        [SerializeField] private GameObject _modalTextCardPrefab;

        [Header("1. Stage Select")]
        [SerializeField] private GameObject _stageSelectRoot;
        [SerializeField] private BthUiButton _stageCloseTop;
        [SerializeField] private BthUiButton _stageBackBtn;
        [SerializeField] private BthUiButton _stageStartBtn;
        [SerializeField] private BthStageRowCard[] _stageRows;
        [SerializeField] private UnityEngine.UI.Image _stageDetailLandscape;
        [SerializeField] private UnityEngine.UI.RawImage _stageBossPortrait;
        [SerializeField] private TMP_Text _stageBossName;
        [SerializeField] private TMP_Text _stageBossStats;
        [SerializeField] private UnityEngine.UI.ScrollRect _stagePuzzleScroll;
        [SerializeField] private TMP_Text _stagePuzzleText;

        [Header("2. Lore")]
        [SerializeField] private GameObject _loreRoot;
        [SerializeField] private BthUiButton _loreCloseTop;
        [SerializeField] private BthUiButton _loreCloseFooter;
        [SerializeField] private UnityEngine.UI.ScrollRect _loreScroll;
        [SerializeField] private RectTransform _loreContent;

        [Header("3. Tutorial")]
        [SerializeField] private GameObject _tutorialRoot;
        [SerializeField] private BthUiButton _tutorialCloseTop;
        [SerializeField] private BthUiButton _tutorialCloseFooter;
        [SerializeField] private UnityEngine.UI.ScrollRect _tutorialScroll;
        [SerializeField] private RectTransform _tutorialContent;

        [Header("4. Credits")]
        [SerializeField] private GameObject _creditsRoot;
        [SerializeField] private BthUiButton _creditsCloseTop;
        [SerializeField] private BthUiButton _creditsCloseFooter;

        [Header("5. Battle Info")]
        [SerializeField] private GameObject _battleInfoRoot;
        [SerializeField] private TMP_Text _battleInfoSubtitle;
        [SerializeField] private BthUiButton _battleInfoCloseTop;
        [SerializeField] private BthUiButton _battleInfoCloseFooter;
        [SerializeField] private BthUiButton[] _battleInfoTabs;
        [SerializeField] private UnityEngine.UI.ScrollRect _battleInfoScroll;
        [SerializeField] private RectTransform _battleInfoContent;

        [Header("6. Learned Skills (Codex)")]
        [SerializeField] private GameObject _codexRoot;
        [SerializeField] private TMP_Text _codexSubtitle;
        [SerializeField] private BthUiButton _codexCloseTop;
        [SerializeField] private BthUiButton _codexCloseFooter;
        [SerializeField] private UnityEngine.UI.ScrollRect _codexScroll;
        [SerializeField] private RectTransform _codexContent;

        [Header("7. Settings")]
        [SerializeField] private GameObject _settingsRoot;
        [SerializeField] private BthUiButton _settingsCloseTop;
        [SerializeField] private BthUiButton _settingsSaveBtn;
        [SerializeField] private UnityEngine.UI.Slider _masterSlider;
        [SerializeField] private TMP_Text _masterPercent;
        [SerializeField] private UnityEngine.UI.Slider _bgmSlider;
        [SerializeField] private TMP_Text _bgmPercent;
        [SerializeField] private UnityEngine.UI.Slider _sfxSlider;
        [SerializeField] private TMP_Text _sfxPercent;
        [SerializeField] private BthUiButton[] _speedButtons;
        [SerializeField] private BthUiButton[] _resolutionButtons;
        [SerializeField] private UnityEngine.UI.Toggle _fullscreenToggle;
        [SerializeField] private UnityEngine.UI.Toggle _gridToggle;
        [SerializeField] private UnityEngine.UI.Toggle _dangerToggle;
        [SerializeField] private UnityEngine.UI.Toggle _devStageToggle;

        [Header("8. Pause")]
        [SerializeField] private GameObject _pauseRoot;
        [SerializeField] private TMP_Text _pauseSubtitle;
        [SerializeField] private TMP_Text _pauseFooterNote;
        [SerializeField] private BthUiButton _pauseCloseTop;
        [SerializeField] private BthUiButton _pauseResumeBtn;
        [SerializeField] private BthUiButton _pauseCodexBtn;
        [SerializeField] private BthUiButton _pauseTutorialBtn;
        [SerializeField] private BthUiButton _pauseRewindBtn;
        [SerializeField] private BthUiButton _pauseRetryStageBtn;
        [SerializeField] private BthUiButton _pauseResetRunBtn;
        [SerializeField] private BthUiButton _pauseSettingsBtn;
        [SerializeField] private BthUiButton _pauseMenuBtn;

        [Header("9. Stage Result")]
        [SerializeField] private GameObject _resultRoot;
        [SerializeField] private TMP_Text _resultKicker;
        [SerializeField] private TMP_Text _resultTitle;
        [SerializeField] private TMP_Text _resultSubtitle;
        [SerializeField] private TMP_Text _resultBody;
        [SerializeField] private TMP_Text _resultStats;
        [SerializeField] private BthUiButton _resultMenuEndingBtn;
        [SerializeField] private BthUiButton _resultNewRunEndingBtn;
        [SerializeField] private BthUiButton _resultRewindBtn;
        [SerializeField] private BthUiButton _resultNextOrRetryBtn;
        [SerializeField] private BthUiButton _resultMenuBtn;

        private static readonly float[] SpeedOptions = { 1f, 1.5f, 2f };

        private GameBootstrap _bound;
        private bool _syncingSettings;
        private bool _loreBuilt;
        private bool _tutorialBuilt;
        private string _lastCodexSig;
        private string _lastBattleInfoSig;
        private int _lastStageIndex = -1;
        private bool _wasSettingsOpen;
        private bool _wasLoreOpen;
        private bool _wasTutorialOpen;
        private bool _wasBattleInfoOpen;
        private bool _wasCodexOpen;
        private bool _wasStageSelectOpen;

        public void Bind(GameBootstrap bootstrap)
        {
            if (bootstrap == null || _bound == bootstrap) return;
            _bound = bootstrap;

            Wire(_stageCloseTop, () => _bound.CloseUtilityModal());
            Wire(_stageBackBtn, () => _bound.CloseUtilityModal());
            Wire(_stageStartBtn, () =>
            {
                var stages = StageCatalog.All();
                int idx = Mathf.Clamp(_bound.SelectedMenuStageIndex, 0, stages.Count - 1);
                _bound.SelectStageFromMenu(stages[idx].Id);
            });
            if (_stageRows != null)
            {
                for (int i = 0; i < _stageRows.Length; i++)
                {
                    int idx = i;
                    var row = _stageRows[i];
                    if (row != null && row.Button != null)
                    {
                        row.Button.onClick.RemoveAllListeners();
                        row.Button.onClick.AddListener(() => _bound.SetSelectedMenuStageIndex(idx));
                    }
                }
            }

            Wire(_loreCloseTop, () => _bound.CloseUtilityModal());
            Wire(_loreCloseFooter, () => _bound.CloseUtilityModal());
            Wire(_tutorialCloseTop, () => _bound.CloseUtilityModal());
            Wire(_tutorialCloseFooter, () => _bound.CloseUtilityModal());
            Wire(_creditsCloseTop, () => _bound.CloseUtilityModal());
            Wire(_creditsCloseFooter, () => _bound.CloseUtilityModal());
            Wire(_battleInfoCloseTop, () => _bound.CloseUtilityModal());
            Wire(_battleInfoCloseFooter, () => _bound.CloseUtilityModal());
            if (_battleInfoTabs != null)
            {
                for (int i = 0; i < _battleInfoTabs.Length; i++)
                {
                    int tab = i;
                    Wire(_battleInfoTabs[i], () => _bound.SetBattleInfoTab(tab));
                }
            }

            Wire(_codexCloseTop, () => _bound.CloseUtilityModal());
            Wire(_codexCloseFooter, () => _bound.CloseUtilityModal());

            Wire(_settingsCloseTop, () => _bound.SaveSettingsAndClose());
            Wire(_settingsSaveBtn, () => _bound.SaveSettingsAndClose());
            WireSlider(_masterSlider, v => { _bound.Options.MasterVolume = v; _bound.ApplyAudioOptions(); UpdatePercent(_masterPercent, v); });
            WireSlider(_bgmSlider, v => { _bound.Options.BgmVolume = v; _bound.ApplyAudioOptions(); UpdatePercent(_bgmPercent, v); });
            WireSlider(_sfxSlider, v => { _bound.Options.SfxVolume = v; _bound.ApplyAudioOptions(); UpdatePercent(_sfxPercent, v); });
            if (_speedButtons != null)
            {
                for (int i = 0; i < _speedButtons.Length && i < SpeedOptions.Length; i++)
                {
                    float spd = SpeedOptions[i];
                    Wire(_speedButtons[i], () => { _bound.Options.AnimationSpeed = spd; _bound.ApplyAudioOptions(); _bound.PlayUiSelectSfx(); });
                }
            }
            if (_resolutionButtons != null)
            {
                for (int i = 0; i < _resolutionButtons.Length && i < GameOptionsModel.SupportedResolutions.Length; i++)
                {
                    int resIdx = i;
                    Wire(_resolutionButtons[i], () => { _bound.Options.ResolutionIndex = resIdx; _bound.PlayUiSelectSfx(); });
                }
            }
            WireToggle(_fullscreenToggle, v => { _bound.Options.Fullscreen = v; _bound.PlayUiSelectSfx(); });
            WireToggle(_gridToggle, v => { _bound.Options.ShowGridOverlay = v; _bound.PlayUiSelectSfx(); });
            WireToggle(_dangerToggle, v => { _bound.Options.ShowDangerZoneWarning = v; _bound.PlayUiSelectSfx(); });
            WireToggle(_devStageToggle, v => { _bound.Options.ShowDevStageBar = v; _bound.PlayUiSelectSfx(); });

            Wire(_pauseCloseTop, () => _bound.TogglePause());
            Wire(_pauseResumeBtn, () => _bound.TogglePause());
            Wire(_pauseCodexBtn, () => _bound.ToggleLearnedSkillsModal());
            Wire(_pauseTutorialBtn, () => _bound.ToggleTutorialModal());
            Wire(_pauseRewindBtn, () => { _bound.SetPaused(false); _bound.ExecuteRewind(); });
            Wire(_pauseRetryStageBtn, () => _bound.LoadStage(_bound.CurrentStageId, playIntro: false));
            Wire(_pauseResetRunBtn, () => _bound.ResetRun());
            Wire(_pauseSettingsBtn, () => _bound.OpenSettingsModal());
            Wire(_pauseMenuBtn, () => _bound.EnterMainMenu());

            Wire(_resultMenuEndingBtn, () => _bound.EnterMainMenu());
            Wire(_resultNewRunEndingBtn, () => _bound.ResetRun());
            Wire(_resultRewindBtn, () => _bound.ExecuteRewind());
            Wire(_resultNextOrRetryBtn, () =>
            {
                var res = _bound.Session?.State?.Result ?? StageResult.None;
                bool win = res == StageResult.Victory;
                _bound.LoadStage(win ? GameBootstrap.GetNextStageId(_bound.CurrentStageId) : _bound.CurrentStageId, playIntro: win);
            });
            Wire(_resultMenuBtn, () => _bound.EnterMainMenu());
        }

        public void Refresh(GameBootstrap bootstrap)
        {
            if (bootstrap == null) return;
            Bind(bootstrap);

            bool showStageSelect = bootstrap.ShowStageSelectModal;
            bool showLore = bootstrap.ShowLoreModal;
            bool showTutorial = bootstrap.ShowTutorialModal;
            bool showCredits = bootstrap.ShowCreditsModal;
            bool showBattleInfo = bootstrap.ShowBattleInfoModal && bootstrap.Session?.State != null;
            bool showCodex = bootstrap.ShowLearnedSkillsModal;
            bool showSettings = bootstrap.ShowSettingsModal;

            bool anyUtility = showStageSelect || showLore || showTutorial || showCredits || showBattleInfo || showCodex || showSettings;
            bool showPause = bootstrap.IsPaused && !anyUtility && bootstrap.ScreenState != AppScreenState.MainMenu;
            bool showResult = bootstrap.CanShowStageResult && !bootstrap.HasOverlayModal;

            SetActive(_stageSelectRoot, showStageSelect);
            SetActive(_loreRoot, showLore);
            SetActive(_tutorialRoot, showTutorial);
            SetActive(_creditsRoot, showCredits);
            SetActive(_battleInfoRoot, showBattleInfo);
            SetActive(_codexRoot, showCodex);
            SetActive(_settingsRoot, showSettings);
            SetActive(_pauseRoot, showPause);
            SetActive(_resultRoot, showResult);

            if (showStageSelect) RefreshStageSelect(bootstrap);
            else _wasStageSelectOpen = false;
            if (showLore)
            {
                EnsureLoreCards();
                if (!_wasLoreOpen && _loreScroll != null) _loreScroll.verticalNormalizedPosition = 1f;
            }
            _wasLoreOpen = showLore;

            if (showTutorial)
            {
                EnsureTutorialCards();
                if (!_wasTutorialOpen && _tutorialScroll != null) _tutorialScroll.verticalNormalizedPosition = 1f;
            }
            _wasTutorialOpen = showTutorial;

            if (showBattleInfo)
            {
                RefreshBattleInfo(bootstrap);
                if (!_wasBattleInfoOpen && _battleInfoScroll != null) _battleInfoScroll.verticalNormalizedPosition = 1f;
            }
            _wasBattleInfoOpen = showBattleInfo;

            if (showCodex)
            {
                RefreshCodex(bootstrap);
                if (!_wasCodexOpen && _codexScroll != null) _codexScroll.verticalNormalizedPosition = 1f;
            }
            _wasCodexOpen = showCodex;

            if (showSettings) RefreshSettings(bootstrap);
            else _wasSettingsOpen = false;
            if (showPause) RefreshPause(bootstrap);
            if (showResult) RefreshResult(bootstrap);
        }

        private void RefreshStageSelect(GameBootstrap bootstrap)
        {
            var stages = StageCatalog.All();
            int selectedIdx = Mathf.Clamp(bootstrap.SelectedMenuStageIndex, 0, stages.Count - 1);
            if (_wasStageSelectOpen && _lastStageIndex == selectedIdx) return;
            _wasStageSelectOpen = true;
            _lastStageIndex = selectedIdx;
            if (_stagePuzzleScroll != null) _stagePuzzleScroll.verticalNormalizedPosition = 1f;

            if (_stageRows != null)
            {
                for (int i = 0; i < _stageRows.Length; i++)
                {
                    var row = _stageRows[i];
                    if (row == null) continue;
                    bool visible = i < stages.Count;
                    row.gameObject.SetActive(visible);
                    if (!visible) continue;

                    var stage = stages[i];
                    string name = stage.DisplayName;
                    int colon = name.IndexOf(':');
                    if (colon >= 0) name = name.Substring(colon + 1).Trim();
                    int dimensions = name.LastIndexOf(" (", StringComparison.Ordinal);
                    if (dimensions > 0) name = name.Substring(0, dimensions);

                    bool selected = selectedIdx == i;
                    row.SetData(
                        ArtCatalog.GetEnvironmentSprite(stage.Id),
                        selected ? $"ẢI {i + 1:00} · ĐANG CHỌN" : $"ẢI {i + 1:00}",
                        name,
                        $"{stage.Width} × {stage.Height} ô   ·   {stage.TurnLimit} lượt",
                        selected);
                }
            }

            var chosen = stages[selectedIdx];
            if (_stageDetailLandscape != null) _stageDetailLandscape.sprite = ArtCatalog.GetEnvironmentSprite(chosen.Id);
            var boss = chosen.Spawns.Count > 0 ? chosen.Spawns[0].Definition : null;
            if (boss != null)
            {
                if (_stageBossPortrait != null) _stageBossPortrait.texture = ArtCatalog.GetPortrait(boss.PortraitId);
                BthUiUtils.SetText(_stageBossName, boss.DisplayName);
                BthUiUtils.SetText(_stageBossStats, $"HP {boss.MaxHp}   ·   ATK {boss.Attack}   ·   Giáp {boss.Armor}");
            }
            BthUiUtils.SetText(_stagePuzzleText, StageCatalog.GetPuzzleDescription(chosen.Id));
            if (_stageStartBtn != null) _stageStartBtn.SetLabel($"Bắt đầu ải {selectedIdx + 1}");
        }

        private void EnsureLoreCards()
        {
            if (_loreBuilt || _loreContent == null) return;
            _loreBuilt = true;
            var acts = DialogueCatalog.GetThreeActsLore();
            var cards = new List<(string Title, string Body)>(acts.Count);
            for (int i = 0; i < acts.Count; i++) cards.Add((acts[i].Title, acts[i].Content));
            PopulateCards(_loreContent, cards);
            if (_loreScroll != null) _loreScroll.verticalNormalizedPosition = 1f;
        }

        private void EnsureTutorialCards()
        {
            if (_tutorialBuilt || _tutorialContent == null) return;
            _tutorialBuilt = true;
            var cards = new List<(string Title, string Body)>
            {
                ("01 · Bàn cờ chiến thuật",
                    "Mỗi lượt có 2 AP: một lần di chuyển tối đa 2 ô và một lần đánh, dùng kỹ năng hoặc Guard.\n\n" +
                    "Telegraph đánh dấu các ô Boss sắp tấn công. Di chuyển ra ngoài vùng đỏ hoặc nấp sau trụ đá để chặn đường nhìn.\n\n" +
                    "Sàn nứt có thể sập thành vực; đầm độc tốn 2 bước và gây 3 HP sát thương; dung nham gây 4 HP; rương hồi ngay 4 HP."),
                ("02 · Duel — đối đầu trực diện",
                    "Khi HP Boss xuống dưới 70%, trận đấu chuyển sang Duel 1v1. Mỗi vòng chọn một trong ba chiêu Clash.\n\n" +
                    "Chiêu Boss mới gặp được che bằng ???. Giao chiến hoặc Clash để giải mã và ghi vào sổ tay. Dự báo Thắng/Hòa/Thua được mở khi bật Gợi ý [H].\n\n" +
                    "Thắng gây hiệu ứng Stagger, Poison hoặc Flanked tùy Boss và tự đánh kết liễu. Hòa: mỗi bên mất 10% uy lực. Thua: nhận nguyên uy lực Boss."),
                ("03 · Tua ngược và ký ức",
                    "Bấm Rewind [R] để trở về checkpoint đầu lượt hoặc đầu Duel. Chiêu Boss đã giải mã và các đòn khắc chế từng thắng Clash được giữ trong sổ tay [K] qua Rewind và khi chuyển ải.\n\n" +
                    "Chơi lại một ải giữ ký ức đã học. Bắt đầu một hành trình mới sẽ xóa ký ức của lượt chạy trước."),
                ("04 · Các phím đồng hành",
                    "[G] Di chuyển    [S] Chém thường    [D] Guard\n" +
                    "[1] Trảm Tốc    [2] Bùng Nổ Hoại Tử    [E / 3] Bước Nhảy Thời Gian\n" +
                    "[Space] Kết thúc lượt / Qua thoại    [R] Rewind\n" +
                    "[H] Gợi ý Duel    [K] Chiêu đã học    [ESC] Đóng bảng / Tạm dừng")
            };
            PopulateCards(_tutorialContent, cards);
            if (_tutorialScroll != null) _tutorialScroll.verticalNormalizedPosition = 1f;
        }

        private void RefreshBattleInfo(GameBootstrap bootstrap)
        {
            var state = bootstrap.Session.State;
            BthUiUtils.SetText(_battleInfoSubtitle, state.Stage.DisplayName);

            int tab = bootstrap.BattleInfoTab;
            if (_battleInfoTabs != null)
            {
                string[] tabLabels = { "Mục tiêu", "Địa hình & lệnh", $"Nhật ký ({bootstrap.CombatLog.Count})" };
                for (int i = 0; i < _battleInfoTabs.Length && i < tabLabels.Length; i++)
                {
                    if (_battleInfoTabs[i] == null) continue;
                    _battleInfoTabs[i].SetLabel(tabLabels[i]);
                    _battleInfoTabs[i].SetPrimaryStyle(tab == i, _theme);
                }
            }

            string sig = $"{tab}|{bootstrap.CurrentStageId}|{bootstrap.CombatLog.Count}|{bootstrap.InspectedCoord}|{bootstrap.CommandMode}|{state.Turn.TurnIndex}|{state.Units.Boss?.Hp}|{state.Units.Player?.Hp}|{bootstrap.CombatBannerText}";
            if (string.Equals(_lastBattleInfoSig, sig, StringComparison.Ordinal)) return;
            _lastBattleInfoSig = sig;

            var entries = new List<(string Title, string Body)>();
            if (tab == 0)
            {
                entries.Add(("Mục tiêu của ải", StageCatalog.GetPuzzleDescription(bootstrap.CurrentStageId)));
                if (state.Units.Boss is UnitState boss)
                    entries.Add((boss.Definition.DisplayName,
                        $"HP {boss.Hp}/{boss.MaxHp} · ATK {boss.Definition.Attack} · Giáp {boss.Definition.Armor}\nHiệu ứng: {GameBootstrap.FormatStatusSummary(boss)}"));
                if (state.Units.Player is UnitState player)
                    entries.Add(("Kẻ Lang Thang",
                        $"HP {player.Hp}/{player.MaxHp} · AP {player.ActionPoints}/{state.Rules.ApPerTurn}\nHiệu ứng: {GameBootstrap.FormatStatusSummary(player)}\nVòng lặp: {state.Knowledge.Deaths} · Chiêu Boss đã học: {state.Knowledge.KnownBossSkillCount}"));
                if (!string.IsNullOrWhiteSpace(bootstrap.CombatBannerText))
                    entries.Add(("Diễn biến hiện tại", bootstrap.CombatBannerText));
            }
            else if (tab == 1)
            {
                entries.Add(bootstrap.GetTacticalInformation());
                entries.Add(("Thao tác đang chọn", bootstrap.GetSelectedCommandTip()));
                entries.Add(("Đọc vùng nguy hiểm", "Ô đỏ là vùng Boss chuẩn bị tấn công. Tận dụng địa hình che tầm nhìn, né telegraph và quan sát số lượt còn lại trước khi sàn nứt sập."));
            }
            else
            {
                entries.Add(("Diễn biến trong ải", bootstrap.CombatLog.Count == 0
                    ? "Chưa có sự kiện chiến đấu."
                    : string.Join("\n\n", bootstrap.CombatLog)));
            }

            PopulateCards(_battleInfoContent, entries);
            if (_battleInfoScroll != null) _battleInfoScroll.verticalNormalizedPosition = 1f;
        }

        private void RefreshCodex(GameBootstrap bootstrap)
        {
            var knowledge = bootstrap.Session?.Knowledge;
            var seen = knowledge != null ? knowledge.GetSeenBossSkillIds() : Array.Empty<string>();
            BthUiUtils.SetText(_codexSubtitle, $"{seen.Count} chiêu Boss đã giải mã   ·   {knowledge?.Deaths ?? 0} vòng lặp   ·   Ký ức theo bạn qua các ải.");

            string sig = $"{bootstrap.CurrentStageId}|{seen.Count}|{knowledge?.Deaths ?? 0}|{bootstrap.Session?.State?.Duel?.State?.BossSkillId}";
            if (knowledge != null)
            {
                for (int i = 0; i < seen.Count; i++)
                {
                    sig += "|" + seen[i] + ":" + knowledge.GetWonClashPlayerSkills(seen[i]).Count;
                }
            }
            if (string.Equals(_lastCodexSig, sig, StringComparison.Ordinal)) return;
            _lastCodexSig = sig;

            var cards = new List<(string Title, string Body)>();
            cards.Add(("01 · TUYỆT KỸ BOSS & KHẮC CHẾ", string.Empty));
            if (seen.Count == 0)
            {
                cards.Add(("Chưa có ký ức về tuyệt kỹ",
                    "Giao chiến trên bàn cờ hoặc Clash trong Duel để giải mã chiêu Boss. Thông tin chiêu và các đòn khắc chế từng thắng sẽ được ghi lại tại đây."));
            }
            for (int i = 0; i < seen.Count; i++)
            {
                string id = seen[i];
                bootstrap.Session.Skills.TryGet(id, out var skill);
                var counters = knowledge.GetWonClashPlayerSkills(id);
                var counterNames = new List<string>(counters.Count);
                for (int j = 0; j < counters.Count; j++)
                    counterNames.Add(bootstrap.Session.Skills.TryGet(counters[j], out var counter) ? counter.DisplayName : counters[j]);
                string stats = skill == null ? "Thông tin chiêu đang được ghi nhận."
                    : $"Hệ {skill.Element.Value}   ·   Uy lực Duel {skill.Power}   ·   Sát thương bàn cờ {skill.BoardPower}";
                string learned = counterNames.Count > 0
                    ? "Khắc chế đã thắng Clash: " + string.Join(", ", counterNames)
                    : "Chưa ghi nhận đòn khắc chế. Thắng một vòng Duel để lưu lại lời giải.";
                cards.Add((skill?.DisplayName ?? id, stats + "\n\n" + learned));
            }

            var hidden = new HashSet<string>(StringComparer.Ordinal);
            var duelSkills = bootstrap.Session?.State?.Stage?.Duel?.BossSkillIds;
            var boardSkills = bootstrap.Session?.State?.Units?.Boss?.Definition?.SkillIds;
            if (duelSkills != null)
                foreach (string id in duelSkills)
                    if (!string.IsNullOrEmpty(id) && (knowledge == null || !knowledge.HasSeenBossSkill(id))) hidden.Add(id);
            if (boardSkills != null)
                foreach (string id in boardSkills)
                    if (!string.IsNullOrEmpty(id) && (knowledge == null || !knowledge.HasSeenBossSkill(id))) hidden.Add(id);

            foreach (string ignored in hidden)
            {
                cards.Add(("??? · Chưa giải mã", "Hệ: ???   ·   Uy lực: ???   ·   Khắc chế: chưa rõ\nGiao chiến hoặc Clash với Boss ải này để mở khóa thông tin."));
            }

            cards.Add(("02 · KỸ NĂNG CỦA KẺ LANG THANG", string.Empty));
            foreach (string id in UnitCatalog.CreateWanderer().SkillIds)
            {
                if (bootstrap.Session == null || !bootstrap.Session.Skills.TryGet(id, out var skill)) continue;
                string clash = skill.IsClashSkill ? $"Uy lực Clash {skill.Power}" : "Chỉ bàn cờ";
                cards.Add((skill.DisplayName,
                    $"Hệ {skill.Element.Value}   ·   {clash}\nTầm {skill.RangeMin}–{skill.RangeMax} ô   ·   Sát thương bàn cờ {skill.BoardPower}   ·   Hồi chiêu {skill.CooldownTurns} lượt"));
            }

            PopulateCards(_codexContent, cards);
            if (_codexScroll != null) _codexScroll.verticalNormalizedPosition = 1f;
        }

        private void RefreshSettings(GameBootstrap bootstrap)
        {
            var opts = bootstrap.Options;
            _syncingSettings = true;
            if (!_wasSettingsOpen)
            {
                _wasSettingsOpen = true;
                if (_masterSlider != null) _masterSlider.SetValueWithoutNotify(opts.MasterVolume);
                if (_bgmSlider != null) _bgmSlider.SetValueWithoutNotify(opts.BgmVolume);
                if (_sfxSlider != null) _sfxSlider.SetValueWithoutNotify(opts.SfxVolume);
                if (_fullscreenToggle != null) _fullscreenToggle.SetIsOnWithoutNotify(opts.Fullscreen);
                if (_gridToggle != null) _gridToggle.SetIsOnWithoutNotify(opts.ShowGridOverlay);
                if (_dangerToggle != null) _dangerToggle.SetIsOnWithoutNotify(opts.ShowDangerZoneWarning);
                if (_devStageToggle != null) _devStageToggle.SetIsOnWithoutNotify(opts.ShowDevStageBar);
            }
            UpdatePercent(_masterPercent, opts.MasterVolume);
            UpdatePercent(_bgmPercent, opts.BgmVolume);
            UpdatePercent(_sfxPercent, opts.SfxVolume);

            if (_speedButtons != null)
            {
                for (int i = 0; i < _speedButtons.Length && i < SpeedOptions.Length; i++)
                {
                    _speedButtons[i]?.SetPrimaryStyle(Mathf.Approximately(opts.AnimationSpeed, SpeedOptions[i]), _theme);
                }
            }
            if (_resolutionButtons != null)
            {
                for (int i = 0; i < _resolutionButtons.Length && i < GameOptionsModel.SupportedResolutions.Length; i++)
                {
                    _resolutionButtons[i]?.SetPrimaryStyle(opts.ResolutionIndex == i, _theme);
                }
            }
            _syncingSettings = false;
        }

        private void RefreshPause(GameBootstrap bootstrap)
        {
            string stageName = bootstrap.Session?.State?.Stage?.DisplayName ?? bootstrap.CurrentStageId;
            int knownSkills = bootstrap.Session?.Knowledge?.KnownBossSkillCount ?? 0;
            if (_pauseSubtitle != null) BthUiUtils.SetText(_pauseSubtitle, stageName);
            if (_pauseCodexBtn != null) _pauseCodexBtn.SetLabel($"Chiêu đã học ({knownSkills}) [K]");
            if (_pauseRewindBtn != null)
            {
                _pauseRewindBtn.SetInteractable(bootstrap.ScreenState == AppScreenState.Playing &&
                                                 bootstrap.Session?.State?.Snapshots?.CanRewind == true);
            }
            BthUiUtils.SetText(_pauseFooterNote, $"{bootstrap.Session?.Knowledge?.Deaths ?? 0} vòng lặp  ·  {knownSkills} chiêu Boss đã biết");
        }

        private void RefreshResult(GameBootstrap bootstrap)
        {
            var state = bootstrap.Session.State;
            var result = state.Result;
            bool ending = result == StageResult.EndingA || result == StageResult.EndingB;

            string kicker, title, description;
            if (result == StageResult.EndingA)
            {
                kicker = "KẾT CỤC A"; title = "Lời nói dối vĩnh hằng";
                description = "Kẻ Lang Thang buông gươm và gục ngã dưới nhát kiếm của Eosphoros. Lời nguyền thời gian tan biến; thế gian tiếp tục tôn thờ một lời nói dối hoàn hảo.";
            }
            else if (result == StageResult.EndingB)
            {
                kicker = "KẾT CỤC B"; title = "Tội đồ ẩn cư";
                description = "Kẻ Lang Thang hạ sát Eosphoros trong hầm sâu để dập tắt lời nói dối. Vòng lặp thời gian khép lại, hắn mang danh phản đồ và lặng lẽ bước vào kiếp ẩn cư.";
            }
            else if (result == StageResult.Victory)
            {
                kicker = "HÀNH TRÌNH TIẾP DIỄN"; title = "Vượt qua thử thách";
                description = "Bạn đã hạ gục Boss và hoàn thành câu đố của vùng đất này. Những ký ức về chiêu thức và khắc chế sẽ tiếp tục theo bạn sang ải tiếp theo.";
            }
            else
            {
                kicker = "VÒNG LẶP LẠI BẮT ĐẦU";
                title = result == StageResult.DefeatTurnLimit ? "Thời gian đã cạn" : "Hành trình chưa khép lại";
                description = "Thử thách này đã kết thúc, nhưng ký ức về tuyệt kỹ Boss và các đòn khắc chế vẫn còn. Hãy tua ngược thời gian hoặc chơi lại để thử một hướng đi khác.";
            }

            BthUiUtils.SetText(_resultKicker, kicker);
            BthUiUtils.SetText(_resultTitle, title);
            BthUiUtils.SetText(_resultSubtitle, state.Stage.DisplayName);
            BthUiUtils.SetText(_resultBody, description);
            BthUiUtils.SetText(_resultStats, $"{state.Knowledge.Deaths} vòng lặp   ·   {state.Knowledge.KnownBossSkillCount} chiêu Boss đã học");

            if (_resultMenuEndingBtn != null) _resultMenuEndingBtn.gameObject.SetActive(ending);
            if (_resultNewRunEndingBtn != null) _resultNewRunEndingBtn.gameObject.SetActive(ending);
            if (_resultRewindBtn != null)
            {
                _resultRewindBtn.gameObject.SetActive(!ending);
                if (!ending)
                    _resultRewindBtn.SetInteractable(state.Snapshots.CanRewind);
            }
            if (_resultNextOrRetryBtn != null)
            {
                _resultNextOrRetryBtn.gameObject.SetActive(!ending);
                if (!ending)
                    _resultNextOrRetryBtn.SetLabel(result == StageResult.Victory ? "Tiếp tục hành trình" : "Chơi lại ải này");
            }
            if (_resultMenuBtn != null) _resultMenuBtn.gameObject.SetActive(!ending);
        }

        private void PopulateCards(RectTransform content, List<(string Title, string Body)> items)
        {
            if (content == null || _modalTextCardPrefab == null) return;
            for (int i = content.childCount - 1; i >= 0; i--)
            {
                var child = content.GetChild(i);
                child.gameObject.SetActive(false);
                child.SetParent(null, false);
                Destroy(child.gameObject);
            }
            for (int i = 0; i < items.Count; i++)
            {
                var go = Instantiate(_modalTextCardPrefab, content);
                var card = go.GetComponent<BthModalTextCard>();
                if (card != null) card.SetContent(items[i].Title, items[i].Body);
            }
            UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(content);
        }

        private static void UpdatePercent(TMP_Text label, float value)
        {
            BthUiUtils.SetText(label, $"{Mathf.RoundToInt(value * 100f)}%");
        }

        private static void SetActive(GameObject go, bool active)
        {
            if (go != null && go.activeSelf != active) go.SetActive(active);
        }

        private static void Wire(BthUiButton btn, Action action)
        {
            if (btn == null || btn.Button == null) return;
            btn.Button.onClick.RemoveAllListeners();
            btn.Button.onClick.AddListener(() => action());
        }

        private void WireSlider(UnityEngine.UI.Slider slider, Action<float> onChange)
        {
            if (slider == null) return;
            slider.onValueChanged.RemoveAllListeners();
            slider.onValueChanged.AddListener(v => { if (!_syncingSettings) onChange(v); });
        }

        private void WireToggle(UnityEngine.UI.Toggle toggle, Action<bool> onChange)
        {
            if (toggle == null) return;
            toggle.onValueChanged.RemoveAllListeners();
            toggle.onValueChanged.AddListener(v => { if (!_syncingSettings) onChange(v); });
        }
    }
}
