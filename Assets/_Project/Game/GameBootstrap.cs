using System;
using System.Collections.Generic;
using BTH.Content;
using BTH.Content.Dialogues;
using BTH.Content.Stages;
using BTH.Content.Terrain;
using BTH.Content.Units;
using BTH.Core.Actions;
using BTH.Core.Combat;
using BTH.Core.Grid;
using BTH.Core.Run;
using BTH.Core.Turn;
using BTH.Core.Units;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BTH.Game
{
    public enum PlayerCommandMode
    {
        Move,
        Attack,
        Skill1,
        Skill2,
        Skill3
    }

    public enum AppScreenState
    {
        MainMenu,
        Cutscene,
        Playing
    }

    /// <summary>
    /// Composition Root & Presentation Controller cho Behind the Hero.
    /// Quản lý vòng đời màn hình (Main Menu, Lore, Tutorial, Credits, Cutscene hoạt ảnh, Bàn cờ Phase 1, Duel Phase 2, Pause, Cài đặt, Chiêu đã học).
    /// </summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        private const float UiW = 1280f;
        private const float UiH = 720f;
        private const float TransitionDuration = 1.35f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBoot()
        {
            if (FindAnyObjectByType<GameBootstrap>() == null)
            {
                var go = new GameObject("BTH_GameBootstrap");
                go.AddComponent<GameBootstrap>();
            }
        }

        private GameSession _session;
        private IActionValidator _validator;
        private VfxPopupManager _vfxManager;
        private readonly CutsceneController _cutscene = new CutsceneController();
        private readonly MainMenuView _mainMenu = new MainMenuView();
        private readonly MenuModalView _modals = new MenuModalView();
        private BattleHudView _hud;

        private Transform _boardRoot;
        private StageEnvironmentView _environment;
        private Transform _unitRoot;
        private readonly Dictionary<GridCoord, SpriteRenderer> _tileRenderers = new Dictionary<GridCoord, SpriteRenderer>();
        private readonly Dictionary<GridCoord, SpriteRenderer> _overlayRenderers = new Dictionary<GridCoord, SpriteRenderer>();
        private readonly Dictionary<UnitId, UnitSpriteAnimator> _unitAnimators = new Dictionary<UnitId, UnitSpriteAnimator>();
        private readonly List<IDisposable> _eventSubs = new List<IDisposable>();

        private HlinhBgmPlayer _bgm;
        private AudioSource _sfxSource;

        private AppScreenState _screenState = AppScreenState.MainMenu;
        private bool _hasActiveRun;
        private bool _isPaused;
        private bool _showStageSelectModal;
        private bool _showLearnedSkillsModal;
        private bool _showSettingsModal;
        private bool _showLoreModal;
        private bool _showTutorialModal;
        private bool _showCreditsModal;
        private bool _showBattleInfo;
        private int _battleInfoTab;
        private Vector2 _battleInfoScroll;
        private GridCoord _inspectedCoord = GridCoord.None;
        private bool _showDuelHint;
        private Vector2 _codexScroll;
        private Vector2 _loreScroll;
        private Vector2 _tutorialScroll;
        private Vector2 _stageDetailScroll;
        private int _selectedMenuStageIndex;
        private float _menuAnimTime;

        private string _currentStageId = "stage-1";
        private PlayerCommandMode _cmdMode = PlayerCommandMode.Move;
        private GridCoord _hoverCoord = GridCoord.None;
        private readonly HashSet<GridCoord> _validTargetCells = new HashSet<GridCoord>();
        private readonly HashSet<GridCoord> _previewPathCells = new HashSet<GridCoord>();
        private readonly HashSet<GridCoord> _aoePreviewCells = new HashSet<GridCoord>();
        private readonly List<string> _combatLog = new List<string>();
        private readonly GameOptionsModel _options = new GameOptionsModel();

        private DialogueRunner _dialogueRunner;
        private bool _outroShownForStage;
        private string _combatBannerText = "Lượt của Kẻ Lang Thang — Chọn ô để Di chuyển hoặc Tấn công.";
        private float _transitionTimer;
        private float _enemyBeatTimer;
        private string _lastDuelRoundNotice = string.Empty;
        private string _lastNewlyRevealedBossSkillId;
        private float _duelVfxTimer;
        private string _activeDuelVfxId = "swift-slash";
        private bool _duelVfxOnBoss = true;
        private int _duelFinisherHitsShown;

        private Camera _mainCam;
        private Vector3 _camBasePos = new Vector3(0f, 0f, -10f);
        private float _shakeTimer;
        private float _shakeStrength;

        // Cached GUIStyles (0 allocation trong OnGUI)
        private GUIStyle _panelStyle;
        private GUIStyle _subPanelStyle;
        private GUIStyle _headerStyle;
        private GUIStyle _labelStyle;
        private GUIStyle _mutedLabelStyle;
        private GUIStyle _boldLabelStyle;
        private GUIStyle _centerBoldStyle;
        private GUIStyle _phase2BannerStyle;
        private GUIStyle _popupStyle;
        private GUIStyle _btnStyle;
        private GUIStyle _activeBtnStyle;
        private GUIStyle _centerBtnStyle;
        private GUIStyle _centerActiveBtnStyle;
        private GUIStyle _badgeWinStyle;
        private GUIStyle _badgeDrawStyle;
        private GUIStyle _badgeLoseStyle;
        private GUIStyle _badgeInfoStyle;
        private GUIStyle _smallBadgeStyle;
        private bool _stylesInitialized;

        private static readonly string[] PlayerActiveSkills = { "swift-slash", "necrotic-burst", "temporal-step" };
        private static readonly string[] StageIds = { "stage-1", "stage-2", "stage-3", "stage-4", "stage-5" };

        public GameSession Session => _session;
        public string CurrentStageId => _currentStageId;
        public DialogueRunner ActiveDialogue => _dialogueRunner;
        public bool HasActiveDialogue => _screenState == AppScreenState.Cutscene &&
            _dialogueRunner != null && !_dialogueRunner.IsFinished;
        public bool CanShowStageResult => _screenState == AppScreenState.Playing &&
            _session?.State?.IsOver == true && !HasActiveDialogue;
        private bool HasUtilityModal => _showSettingsModal || _showLearnedSkillsModal || _showStageSelectModal ||
            _showLoreModal || _showTutorialModal || _showCreditsModal || _showBattleInfo;
        public CutsceneController Cutscene => _cutscene;
        public AppScreenState ScreenState => _screenState;
        public bool HasActiveRun => _hasActiveRun;
        public bool IsPaused => _isPaused;
        public bool ShowDuelHint => _showDuelHint;
        public bool ShowLearnedSkillsModal => _showLearnedSkillsModal;
        public bool ShowSettingsModal => _showSettingsModal;
        public bool ShowStageSelectModal => _showStageSelectModal;
        public bool ShowLoreModal => _showLoreModal;
        public bool ShowTutorialModal => _showTutorialModal;
        public bool ShowCreditsModal => _showCreditsModal;
        public IReadOnlyList<string> CombatLog => _combatLog;
        public IReadOnlyCollection<GridCoord> AoePreviewCells => _aoePreviewCells;

        private void Awake()
        {
            _options.LoadFromPrefs();
            _options.ApplyDisplaySettings();
            SetupCameraAndAudio();
            ApplyAudioOptions();
            _vfxManager = gameObject.AddComponent<VfxPopupManager>();
            _session = ContentCatalog.CreateSession();
            EnterMainMenu();
        }

        private void ApplyAudioOptions()
        {
            Time.timeScale = _isPaused ? 0f : Mathf.Clamp(_options.AnimationSpeed, 0.5f, 2.5f);
            _bgm?.SetVolume(_options.MasterVolume * _options.BgmVolume);
            if (_sfxSource != null) _sfxSource.volume = _options.MasterVolume * _options.SfxVolume;
        }

        private void SetupCameraAndAudio()
        {
            _mainCam = Camera.main;
            if (_mainCam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                _mainCam = camGo.AddComponent<Camera>();
            }
            _mainCam.orthographic = true;
            _mainCam.backgroundColor = new Color(0.05f, 0.06f, 0.09f, 1f);

            _bgm = new HlinhBgmPlayer(gameObject);

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.loop = false;
            _sfxSource.volume = 0.65f;
        }

        private void PlayBgm(string clipName)
        {
            float pitch = clipName == AudioCatalog.StoryTheme ? 1f : AudioCatalog.DuelPitch;
            _bgm.Play(clipName, pitch);
        }

        private void PlaySfx(string clipName)
        {
            var clip = Resources.Load<AudioClip>("Audio/SFX/" + clipName);
            if (clip != null && _sfxSource != null)
            {
                _sfxSource.PlayOneShot(clip);
            }
        }

        private void PushCombatLog(string entry)
        {
            if (string.IsNullOrWhiteSpace(entry)) return;
            _combatLog.Add(entry);
            if (_combatLog.Count > 64)
            {
                _combatLog.RemoveAt(0);
            }
        }

        private void CloseAllModals()
        {
            _showSettingsModal = false;
            _showLearnedSkillsModal = false;
            _showStageSelectModal = false;
            _showLoreModal = false;
            _showTutorialModal = false;
            _showCreditsModal = false;
            _showBattleInfo = false;
        }

        public void EnterMainMenu()
        {
            _menuAnimTime = 0f;
            _isPaused = false;
            _lastNewlyRevealedBossSkillId = null;
            CloseAllModals();
            _screenState = AppScreenState.MainMenu;
            ApplyAudioOptions();
            SetBoardVisibility(false);
            PlayBgm(AudioCatalog.StoryTheme);
        }

        public void StartNewGame()
        {
            PlaySfx("ui_confirm");
            _isPaused = false;
            CloseAllModals();
            _showDuelHint = false;
            _lastNewlyRevealedBossSkillId = null;

            UnsubscribeAll();
            _session = ContentCatalog.CreateSession();
            LoadStage("stage-1", playIntro: true);
        }

        public void ResetRun()
        {
            PlaySfx("transform_dark");
            _isPaused = false;
            CloseAllModals();
            _showDuelHint = false;
            _lastNewlyRevealedBossSkillId = null;

            if (_session.State != null)
            {
                _session.Restart();
            }
            LoadStage("stage-1", playIntro: true);
        }

        public void ResumeActiveRunFromMenu()
        {
            if (!_hasActiveRun || _session?.State == null)
            {
                StartNewGame();
                return;
            }
            PlaySfx("ui_confirm");
            _isPaused = false;
            CloseAllModals();
            _screenState = (_dialogueRunner != null && !_dialogueRunner.IsFinished)
                ? AppScreenState.Cutscene
                : AppScreenState.Playing;
            ApplyAudioOptions();
            UpdateBoardVisibility();
            if (_screenState == AppScreenState.Playing && _session.State.Duel.IsActive)
            {
                PlayBgm(_session.State.Stage.Duel?.MusicId ?? AudioCatalog.DuelTheme);
            }
        }

        public void SelectStageFromMenu(string stageId)
        {
            PlaySfx("ui_confirm");
            _isPaused = false;
            CloseAllModals();
            LoadStage(stageId, playIntro: true);
        }

        public void TogglePause()
        {
            if (_screenState == AppScreenState.MainMenu) return;
            _isPaused = !_isPaused;
            if (!_isPaused)
            {
                CloseAllModals();
            }
            ApplyAudioOptions();
            PlaySfx("ui_select");
        }

        public void SetPaused(bool paused)
        {
            if (_screenState == AppScreenState.MainMenu) return;
            _isPaused = paused;
            if (!_isPaused)
            {
                CloseAllModals();
            }
            ApplyAudioOptions();
        }

        public void ToggleDuelHint()
        {
            _showDuelHint = !_showDuelHint;
            PlaySfx("ui_select");
        }

        public void ToggleLearnedSkillsModal()
        {
            bool next = !_showLearnedSkillsModal;
            CloseAllModals();
            _showLearnedSkillsModal = next;
            _codexScroll = Vector2.zero;
            PlaySfx("ui_select");
        }

        public void ToggleLoreModal()
        {
            bool next = !_showLoreModal;
            CloseAllModals();
            _showLoreModal = next;
            _loreScroll = Vector2.zero;
            PlaySfx("ui_select");
        }

        public void ToggleTutorialModal()
        {
            bool next = !_showTutorialModal;
            CloseAllModals();
            _showTutorialModal = next;
            _tutorialScroll = Vector2.zero;
            PlaySfx("ui_select");
        }

        public void ToggleCreditsModal()
        {
            bool next = !_showCreditsModal;
            CloseAllModals();
            _showCreditsModal = next;
            PlaySfx("ui_select");
        }

        public void LoadStage(string stageId, bool playIntro = true)
        {
            _dialogueRunner = null;
            _cutscene.Reset();
            _currentStageId = stageId;
            _hasActiveRun = true;
            _isPaused = false;
            _showDuelHint = false;
            CloseAllModals();
            _outroShownForStage = false;
            _transitionTimer = 0f;
            _enemyBeatTimer = 0f;
            _duelFinisherHitsShown = 0;
            _lastDuelRoundNotice = string.Empty;
            _lastNewlyRevealedBossSkillId = null;
            _cmdMode = PlayerCommandMode.Move;
            _combatLog.Clear();
            _inspectedCoord = GridCoord.None;

            UnsubscribeAll();
            _session.StartStage(stageId);
            _validator = new ActionValidator(_session.State.Pathfinder);

            SubscribeEvents();
            RebuildBoardAndUnits();
            RefreshValidTargets();
            UpdateTileOverlays();
            ApplyAudioOptions();

            var introGraph = playIntro ? DialogueCatalog.GetIntro(stageId) : null;
            if (introGraph != null)
            {
                StartCutscene(introGraph, isOutro: false);
            }
            else
            {
                _dialogueRunner = null;
                _screenState = AppScreenState.Playing;
                UpdateBoardVisibility();
            }

            PlayBgm(AudioCatalog.StoryTheme);
            _combatBannerText = "Bắt đầu " + _session.State.Stage.DisplayName + " — Quan sát ô đỏ Telegraph của Boss!";
            PushCombatLog("► Khởi đầu " + _session.State.Stage.DisplayName);
        }

        private void StartCutscene(DialogueGraph graph, bool isOutro)
        {
            _transitionTimer = 0f;
            _enemyBeatTimer = 0f;
            _duelVfxTimer = 0f;
            _dialogueRunner = new DialogueRunner(graph, _session.Knowledge);
            _dialogueRunner.Start();
            _cutscene.Begin(_currentStageId, isOutro, _dialogueRunner.Current, PlaySfx, TriggerCameraShake);
            _screenState = AppScreenState.Cutscene;
            SetBoardVisibility(false);
        }

        public void AdvanceOrCompleteCutscene()
        {
            if (!HasActiveDialogue || _isPaused || HasUtilityModal) return;

            if (!_cutscene.IsLineComplete)
            {
                _cutscene.CompleteCurrentLine(_dialogueRunner.Current);
                PlaySfx("ui_select");
                return;
            }

            if (_dialogueRunner.Current.Choices.Count > 0) return;
            _dialogueRunner.Advance();
            PlaySfx("ui_confirm");
            CheckDialogueFinished();
        }

        public void ChooseCutsceneOption(int choiceIndex)
        {
            if (!HasActiveDialogue || _isPaused || HasUtilityModal || !_cutscene.IsLineComplete) return;
            if (choiceIndex < 0 || choiceIndex >= _dialogueRunner.Current.Choices.Count) return;

            _dialogueRunner.Choose(choiceIndex);
            PlaySfx("ui_confirm");
            CheckDialogueFinished();
        }

        public void SkipCutscene()
        {
            if (!HasActiveDialogue || _isPaused || HasUtilityModal) return;
            int safety = 0;
            DialogueNode lastNode = _dialogueRunner.Current;
            while (_dialogueRunner != null && !_dialogueRunner.IsFinished && safety++ < 40)
            {
                lastNode = _dialogueRunner.Current;
                if (_dialogueRunner.Current.Choices.Count > 0)
                {
                    _cutscene.ShowNode(_dialogueRunner.Current, PlaySfx, TriggerCameraShake);
                    _cutscene.CompleteCurrentLine(_dialogueRunner.Current);
                    break;
                }
                _dialogueRunner.Advance();
            }
            if (_dialogueRunner.IsFinished && _dialogueRunner.Ending != StageResult.None)
                _cutscene.ShowNode(lastNode, null, null);
            PlaySfx("ui_confirm");
            CheckDialogueFinished();
        }

        public void DismissAllDialogue()
        {
            SkipCutscene();
        }

        private void SetBoardVisibility(bool visible)
        {
            if (_boardRoot != null) _boardRoot.gameObject.SetActive(visible);
            if (_unitRoot != null) _unitRoot.gameObject.SetActive(visible);
        }

        private void UpdateBoardVisibility()
        {
            bool showBoard = _screenState == AppScreenState.Playing
                             && _session?.State != null
                             && !_session.State.Duel.IsActive;
            SetBoardVisibility(showBoard);
        }

        private void UnsubscribeAll()
        {
            for (int i = 0; i < _eventSubs.Count; i++)
            {
                _eventSubs[i]?.Dispose();
            }
            _eventSubs.Clear();
        }

        private void SubscribeEvents()
        {
            var ev = _session.Events;
            if (ev == null) return;

            _eventSubs.Add(ev.Subscribe<UnitMovedEvent>((in UnitMovedEvent e) =>
            {
                if (_unitAnimators.TryGetValue(e.Unit, out var anim) && _session.State.Units.TryGet(e.Unit, out var u))
                {
                    anim.MoveToWorld(CoordToWorldForUnit(u));
                    PlaySfx("dash");
                    if (u.Faction == UnitFaction.Player)
                    {
                        PushCombatLog($"• Kẻ Lang Thang tiến tới ({e.To.X},{e.To.Y}).");
                    }
                }
            }));

            _eventSubs.Add(ev.Subscribe<ChestOpenedEvent>((in ChestOpenedEvent e) =>
            {
                Vector3 position = CoordToWorld(e.Coord);
                _vfxManager.SpawnSkillVfx("divine-barrier", position, 1.4f);
                string text = e.HpRestored > 0 ? $"RƯƠNG: +{e.HpRestored} HP!" : "MỞ RƯƠNG!";
                _vfxManager.SpawnPopup(position, text, new Color(0.35f, 1f, 0.55f), 1.5f);
                PlaySfx("checkpoint");
                PushCombatLog($"★ Mở rương tại ({e.Coord.X},{e.Coord.Y}): hồi +{e.HpRestored} HP.");
            }));

            _eventSubs.Add(ev.Subscribe<UnitActedEvent>((in UnitActedEvent e) =>
            {
                if (_unitAnimators.TryGetValue(e.Unit, out var anim))
                {
                    Vector3 targetWorld = e.Target.IsValid ? CoordToWorld(e.Target) : anim.transform.position;
                    anim.TriggerAttack(targetWorld);
                    if (e.Kind == ActionKind.Attack)
                    {
                        _vfxManager.SpawnSkillVfx("swift-slash", targetWorld, 1.25f);
                        PlaySfx("attack1");
                    }
                    else if (e.Kind == ActionKind.Guard)
                    {
                        _vfxManager.SpawnSkillVfx("blade-guard", anim.transform.position, 1.3f);
                        _vfxManager.SpawnPopup(anim.transform.position, "GUARD (-80% DMG)", new Color(0.4f, 0.85f, 1f));
                        PlaySfx("transform_light");
                        PushCombatLog("• Kẻ Lang Thang dựng Guard (-80% sát thương 1 lượt).");
                    }
                }
            }));

            _eventSubs.Add(ev.Subscribe<SkillUsedEvent>((in SkillUsedEvent e) =>
            {
                Vector3 pos = e.Target.IsValid ? CoordToWorld(e.Target) : Vector3.zero;
                if (_unitAnimators.TryGetValue(e.Unit, out var anim))
                {
                    if (!e.Target.IsValid) pos = anim.transform.position;
                    anim.TriggerAttack(pos);
                }
                _vfxManager.SpawnSkillVfx(e.SkillId, pos, 1.55f);
                string actorName = _session.State.Units.TryGet(e.Unit, out var u) ? u.Definition.DisplayName : "Unit";
                if (_session.Skills.TryGet(e.SkillId, out var sk))
                {
                    _combatBannerText = $"{actorName} thi triển [{sk.DisplayName}]!";
                    PushCombatLog($"• {actorName}: [{sk.DisplayName}].");
                }
                PlaySfx(e.Unit == _session.State.Units.Player?.Id ? "attack2" : "boss_attack");
            }));

            _eventSubs.Add(ev.Subscribe<DamageDealtEvent>((in DamageDealtEvent e) =>
            {
                Vector3 pos = e.At.IsValid ? CoordToWorld(e.At) : Vector3.zero;
                if (_unitAnimators.TryGetValue(e.Target, out var targetAnim))
                {
                    pos = targetAnim.transform.position;
                    targetAnim.TriggerHitFlash();
                }
                string tag = e.WasStaggered ? " (STAGGER ×2!)" : (e.WasFlanked ? " (FLANK ×1.5!)" : (e.WasGuarded ? " (GUARD)" : ""));
                bool isPlayerTarget = e.Target == _session.State.Units.Player?.Id;
                Color col = isPlayerTarget ? new Color(1f, 0.32f, 0.32f) : new Color(1f, 0.86f, 0.25f);
                _vfxManager.SpawnPopup(pos, $"-{e.Amount} HP{tag}", col);
                TriggerCameraShake(0.14f, 0.18f);
                if (e.Amount > 0 && !e.Killed)
                {
                    PlaySfx(isPlayerTarget ? "player_hurt" : "enemy_hurt");
                }
                string tName = _session.State.Units.TryGet(e.Target, out var tu) ? tu.Definition.DisplayName : "Mục tiêu";
                PushCombatLog($"  ↳ {tName} nhận -{e.Amount} HP{tag}.");
            }));

            _eventSubs.Add(ev.Subscribe<StatusAppliedEvent>((in StatusAppliedEvent e) =>
            {
                if (_unitAnimators.TryGetValue(e.Unit, out var anim))
                {
                    _vfxManager.SpawnPopup(anim.transform.position + Vector3.up * 0.35f,
                        $"+{e.Status.Value.ToUpperInvariant()} ({e.Duration}T)", new Color(0.75f, 0.52f, 1f));
                }
            }));

            _eventSubs.Add(ev.Subscribe<UnitDiedEvent>((in UnitDiedEvent e) =>
            {
                if (_unitAnimators.TryGetValue(e.Unit, out var anim))
                {
                    anim.TriggerDeath();
                    _vfxManager.SpawnPopup(anim.transform.position, "GỤC NGÃ!", new Color(1f, 0.2f, 0.2f), 1.6f);
                }
                PlaySfx(e.Unit == _session.State.Units.Player?.Id ? "player_death" : "enemy_death");
            }));

            _eventSubs.Add(ev.Subscribe<CellChangedEvent>((in CellChangedEvent e) =>
            {
                RefreshTileVisual(e.Coord);
            }));

            _eventSubs.Add(ev.Subscribe<CellCollapsedEvent>((in CellCollapsedEvent e) =>
            {
                RefreshTileVisual(e.Coord);
                Vector3 w = CoordToWorld(e.Coord);
                _vfxManager.SpawnSkillVfx("earth-crack", w, 1.3f);
                _vfxManager.SpawnPopup(w, "SẬP SÀN -> VỰC THẲM!", new Color(1f, 0.55f, 0.2f));
                TriggerCameraShake(0.2f, 0.25f);
                PushCombatLog($"! Ô ({e.Coord.X},{e.Coord.Y}) sập thành Vực thẳm.");
            }));

            _eventSubs.Add(ev.Subscribe<HazardTriggeredEvent>((in HazardTriggeredEvent e) =>
            {
                Vector3 w = CoordToWorld(e.Coord);
                _vfxManager.SpawnPopup(w, $"BẪY ĐỊA HÌNH -{e.Damage} HP", new Color(0.45f, 1f, 0.45f));
                PushCombatLog($"! Bẫy địa hình tại ({e.Coord.X},{e.Coord.Y}) gây -{e.Damage} HP.");
            }));

            _eventSubs.Add(ev.Subscribe<BossPhaseChangedEvent>((in BossPhaseChangedEvent e) =>
            {
                if (e.Phase == 2)
                {
                    _showDuelHint = false;
                    _enemyBeatTimer = 0f;
                    _duelFinisherHitsShown = 0;
                    _transitionTimer = TransitionDuration;
                    TriggerCameraShake(0.38f, 0.65f);
                    PlaySfx("boss_roar");
                    PlaySfx("transform_dark");
                    PlayBgm(_session.State.Stage.Duel?.MusicId ?? AudioCatalog.DuelTheme);
                    _combatBannerText = "BOSS DƯỚI 70% HP — CHUYỂN CẢNH PHASE 2: DUEL MODE!";
                    PushCombatLog("★ Boss xuống dưới 70% HP → Chuyển Phase 2: Duel Mode!");
                }
            }));

            _eventSubs.Add(ev.Subscribe<RunKnowledgeUpdatedEvent>((in RunKnowledgeUpdatedEvent e) =>
            {
                if (e.Key != null && e.Key.StartsWith(RunKnowledge.BossSkillSeenPrefix, StringComparison.Ordinal))
                {
                    string skillId = e.Key.Substring(RunKnowledge.BossSkillSeenPrefix.Length);
                    _lastNewlyRevealedBossSkillId = skillId;
                    if (_session.Skills.TryGet(skillId, out var revealed))
                    {
                        PushCombatLog($"📖 Giải mã chiêu Boss: {revealed.DisplayName} (Hệ {revealed.Element.Value} · Uy lực {revealed.Power})!");
                    }
                }
            }));

            _eventSubs.Add(ev.Subscribe<ClashResolvedEvent>((in ClashResolvedEvent e) =>
            {
                _activeDuelVfxId = e.PlayerSkillId;
                _duelVfxOnBoss = e.Result != ClashResult.Lose;
                _duelVfxTimer = 0.70f;
                _duelFinisherHitsShown = e.Result == ClashResult.Win
                    ? Math.Max(1, _session.State.Duel?.Definition?.FinisherCount ?? 1)
                    : 0;

                string bossSkillId = _session.State.Duel?.State?.BossSkillId;
                string bName = bossSkillId ?? "Chiêu Boss";
                string bElem = "?";
                if (!string.IsNullOrEmpty(bossSkillId) && _session.Skills.TryGet(bossSkillId, out var bSkill))
                {
                    bName = bSkill.DisplayName;
                    bElem = bSkill.Element.Value;
                }

                bool newlyRevealed = !string.IsNullOrEmpty(bossSkillId) &&
                    string.Equals(_lastNewlyRevealedBossSkillId, bossSkillId, StringComparison.Ordinal);
                _lastNewlyRevealedBossSkillId = null;

                string outcomeVi = e.Result == ClashResult.Win
                    ? $"THẮNG CLASH ({e.PlayerPower} vs {e.BossPower}) -> {_duelFinisherHitsShown} ĐÒN KẾT LIỄU! (Đã lưu Sổ tay)"
                    : (e.Result == ClashResult.Draw
                        ? $"HÒA CLASH ({e.PlayerPower} vs {e.BossPower}) -> MỖI BÊN MẤT 10% UY LỰC!"
                        : $"THUA CLASH ({e.PlayerPower} vs {e.BossPower}) -> NHẬN ĐÒN TUYỆT KỸ BOSS!");

                string notice = newlyRevealed
                    ? $"✦ GIẢI MÃ CHIÊU MỚI: [{bName}] (Hệ {bElem} · Uy lực {e.BossPower}) — {outcomeVi}"
                    : $"[{bName}] — {outcomeVi}";

                _lastDuelRoundNotice = notice;
                _combatBannerText = notice;
                PushCombatLog(notice);
                PlaySfx(e.Result == ClashResult.Win ? "attack3" : "boss_attack");
            }));

            _eventSubs.Add(ev.Subscribe<RewindPerformedEvent>((in RewindPerformedEvent e) =>
            {
                _dialogueRunner = null;
                _cutscene.Reset();
                _screenState = AppScreenState.Playing;
                _outroShownForStage = false;
                _isPaused = false;
                CloseAllModals();
                ApplyAudioOptions();
                _transitionTimer = 0f;
                _enemyBeatTimer = 0f;
                _duelVfxTimer = 0f;
                _duelFinisherHitsShown = 0;
                _lastDuelRoundNotice = string.Empty;
                _lastNewlyRevealedBossSkillId = null;
                _showDuelHint = false;
                RebuildBoardAndUnits();
                RefreshValidTargets();
                UpdateBoardVisibility();

                var player = _session.State.Units.Player;
                if (player != null)
                {
                    _vfxManager.SpawnSkillVfx("rewind", CoordToWorldForUnit(player), 1.8f);
                }

                bool inDuel = _session.State.Turn.Phase == TurnPhase.Duel;
                PlayBgm(inDuel
                    ? (_session.State.Stage.Duel?.MusicId ?? AudioCatalog.DuelTheme)
                    : AudioCatalog.StoryTheme);
                PlaySfx("transform_dark");
                string checkpoint = inDuel ? "ĐẦU DUEL" : $"LƯỢT {e.TurnIndex}";
                _combatBannerText = $"ĐÃ TUA NGƯỢC THỜI GIAN VỀ {checkpoint}! Ký ức chiêu Boss vẫn được giữ.";
                PushCombatLog($"↺ Rewind về {checkpoint} (Ký ức chiêu được bảo toàn).");
            }));

            _eventSubs.Add(ev.Subscribe<CameraShakeHintEvent>((in CameraShakeHintEvent e) =>
            {
                TriggerCameraShake(e.Strength * 0.4f, e.Duration);
            }));

            _eventSubs.Add(ev.Subscribe<StageEndedEvent>((in StageEndedEvent e) =>
            {
                if (e.Result == StageResult.Victory && !_outroShownForStage)
                {
                    _outroShownForStage = true;
                    var outro = DialogueCatalog.GetOutro(_currentStageId);
                    if (outro != null)
                    {
                        StartCutscene(outro, isOutro: true);
                        PlayBgm(AudioCatalog.StoryTheme);
                    }
                }
            }));
        }

        private void TriggerCameraShake(float strength, float duration)
        {
            _shakeStrength = Mathf.Max(_shakeStrength, strength);
            _shakeTimer = Mathf.Max(_shakeTimer, duration);
        }

        private void RebuildBoardAndUnits()
        {
            if (_boardRoot != null) Destroy(_boardRoot.gameObject);
            if (_unitRoot != null) Destroy(_unitRoot.gameObject);

            _tileRenderers.Clear();
            _overlayRenderers.Clear();
            _unitAnimators.Clear();

            var state = _session.State;
            if (state == null) return;

            _boardRoot = new GameObject("BoardRoot").transform;
            _unitRoot = new GameObject("UnitRoot").transform;

            int w = state.Grid.Width;
            int h = state.Grid.Height;

            float boardCenterX = (w - 1) * 0.5f;
            float boardCenterY = (h - 1) * 0.5f;
            _mainCam.rect = BattleHudView.CameraViewport(Screen.width, Screen.height);
            _camBasePos = new Vector3(boardCenterX, boardCenterY + 0.15f, -10f);
            _mainCam.transform.position = _camBasePos;
            _mainCam.orthographicSize = Mathf.Max(4.8f, h * 0.60f);

            _environment = _boardRoot.gameObject.AddComponent<StageEnvironmentView>();
            _environment.Initialize(_currentStageId, w, h);
            _mainCam.backgroundColor = _environment.BackdropColor;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    var coord = new GridCoord(x, y);
                    var tileGo = new GameObject($"Tile_{x}_{y}");
                    tileGo.transform.SetParent(_boardRoot, false);
                    tileGo.transform.position = CoordToWorld(coord);

                    var sr = tileGo.AddComponent<SpriteRenderer>();
                    sr.sortingOrder = 0;
                    _tileRenderers[coord] = sr;
                    RefreshTileVisual(coord);

                    var ovGo = new GameObject("Overlay");
                    ovGo.transform.SetParent(tileGo.transform, false);
                    ovGo.transform.localPosition = new Vector3(0f, 0f, -0.05f);
                    ovGo.transform.localScale = Vector3.one;
                    var ovSr = ovGo.AddComponent<SpriteRenderer>();
                    ovSr.sprite = ArtCatalog.BorderedTileSprite;
                    ovSr.sortingOrder = 5;
                    ovSr.color = new Color(0.22f, 0.45f, 0.78f, 0.22f);
                    _overlayRenderers[coord] = ovSr;
                }
            }

            foreach (var u in state.Units.All)
            {
                SpawnUnitView(u);
            }
        }

        private void SpawnUnitView(UnitState unit)
        {
            var go = new GameObject($"Unit_{unit.Definition.Id}_{unit.Id.Value}");
            go.transform.SetParent(_unitRoot, false);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 20 + (12 - unit.Position.Y);

            var anim = go.AddComponent<UnitSpriteAnimator>();
            float scaleMult = unit.SizeX > 1 ? 1.85f : 1.05f;
            bool flipX = unit.Faction == UnitFaction.Enemy;
            anim.Initialize(unit.Definition.Id, sr, CoordToWorldForUnit(unit), Vector3.one * scaleMult, flipX);
            if (!unit.IsAlive)
            {
                anim.TriggerDeath();
            }
            _unitAnimators[unit.Id] = anim;
        }

        private void RefreshTileVisual(GridCoord coord)
        {
            if (!_tileRenderers.TryGetValue(coord, out var sr) || sr == null) return;
            var cell = _session.State.Grid.Get(coord);
            sr.enabled = true;
            sr.sprite = ArtCatalog.GetTerrainSprite(cell.Terrain, _currentStageId, coord.X, coord.Y);
            sr.color = cell.IsLocked ? new Color(0.5f, 0.25f, 0.25f, 1f) : Color.white;
        }

        private static Vector3 CoordToWorld(GridCoord c)
        {
            return new Vector3(c.X, c.Y, 0f);
        }

        private static Vector3 CoordToWorldForUnit(UnitState u)
        {
            float cx = u.Position.X + (u.SizeX - 1) * 0.5f;
            float cy = u.Position.Y + (u.SizeY - 1) * 0.5f;
            return new Vector3(cx, cy - 0.15f, -0.2f);
        }

        private void RefreshValidTargets()
        {
            _validTargetCells.Clear();
            _previewPathCells.Clear();
            _aoePreviewCells.Clear();
            var state = _session?.State;
            var player = state?.Units?.Player;
            if (state == null || player == null || !player.IsAlive || state.Turn.Phase != TurnPhase.Player)
            {
                return;
            }

            ActionRequest req;
            switch (_cmdMode)
            {
                case PlayerCommandMode.Move:
                    req = ActionRequest.Move(player.Id, player.Position);
                    break;
                case PlayerCommandMode.Attack:
                    req = ActionRequest.Attack(player.Id, player.Position);
                    break;
                case PlayerCommandMode.Skill1:
                    req = ActionRequest.Skill(player.Id, PlayerActiveSkills[0], player.Position);
                    break;
                case PlayerCommandMode.Skill2:
                    req = ActionRequest.Skill(player.Id, PlayerActiveSkills[1], player.Position);
                    break;
                case PlayerCommandMode.Skill3:
                    req = ActionRequest.Skill(player.Id, PlayerActiveSkills[2], player.Position);
                    break;
                default:
                    req = ActionRequest.Move(player.Id, player.Position);
                    break;
            }

            var list = _validator.GetValidTargets(req, state);
            for (int i = 0; i < list.Count; i++)
            {
                _validTargetCells.Add(list[i]);
            }
        }

        private void RefreshHoverPreviews()
        {
            _previewPathCells.Clear();
            _aoePreviewCells.Clear();
            var state = _session?.State;
            if (state == null || !_hoverCoord.IsValid || !state.Grid.InBounds(_hoverCoord))
            {
                return;
            }

            if (_cmdMode == PlayerCommandMode.Move && _validTargetCells.Contains(_hoverCoord))
            {
                var path = TacticalNavigator.PreviewPlayerPath(state, _hoverCoord);
                for (int i = 0; i < path.Count; i++)
                {
                    _previewPathCells.Add(path[i]);
                }
            }
            else if (_cmdMode == PlayerCommandMode.Skill2 && _validTargetCells.Contains(_hoverCoord))
            {
                var cross = GridShapes.Cross(_hoverCoord, 1);
                for (int i = 0; i < cross.Count; i++)
                {
                    if (state.Grid.InBounds(cross[i]))
                    {
                        _aoePreviewCells.Add(cross[i]);
                    }
                }
            }
        }

        private void Update()
        {
            float udt = Time.unscaledDeltaTime;
            _bgm?.Tick(udt);
            _menuAnimTime += udt;

            HandleGlobalEscapeShortcut();

            if (_screenState == AppScreenState.MainMenu)
            {
                SetBoardVisibility(false);
                return;
            }

            if (_session?.State == null) return;

            if (_mainCam != null) _mainCam.rect = BattleHudView.CameraViewport(Screen.width, Screen.height);

            if (_shakeTimer > 0f && !_isPaused)
            {
                _shakeTimer -= udt;
                Vector2 offset = UnityEngine.Random.insideUnitCircle * _shakeStrength;
                _mainCam.transform.position = _camBasePos + new Vector3(offset.x, offset.y, 0f);
                if (_shakeTimer <= 0f)
                {
                    _mainCam.transform.position = _camBasePos;
                    _shakeStrength = 0f;
                }
            }

            if (_screenState == AppScreenState.Cutscene)
            {
                SetBoardVisibility(false);
                if (!_isPaused && !HasUtilityModal && HasActiveDialogue)
                {
                    _cutscene.Tick(udt * Mathf.Clamp(_options.AnimationSpeed, 0.5f, 2.5f),
                        _dialogueRunner.Current, PlaySfx, TriggerCameraShake);
                    HandleCutsceneShortcuts();
                }
                return;
            }

            if (_isPaused)
            {
                return;
            }

            if (_transitionTimer > 0f)
            {
                _transitionTimer = Mathf.Max(0f, _transitionTimer - udt);
            }

            if (_enemyBeatTimer > 0f)
            {
                _enemyBeatTimer = Mathf.Max(0f, _enemyBeatTimer - udt);
            }

            if (_duelVfxTimer > 0f)
            {
                _duelVfxTimer = Mathf.Max(0f, _duelVfxTimer - Time.deltaTime);
            }

            UpdateBoardVisibility();

            if (_transitionTimer > 0f) return;

            bool modalOpen = _showSettingsModal || _showLearnedSkillsModal || _showLoreModal ||
                             _showTutorialModal || _showCreditsModal || _showBattleInfo || _session.State.IsOver;
            HandleGameplayShortcuts(modalOpen);

            bool inDuel = _session.State.Duel.IsActive;
            if (!inDuel)
            {
                if (!modalOpen)
                {
                    UpdateBoardHoverAndClick();
                }
                else
                {
                    _hoverCoord = GridCoord.None;
                    _previewPathCells.Clear();
                    _aoePreviewCells.Clear();
                }
                UpdateTileOverlays();
            }
        }

        private void HandleGlobalEscapeShortcut()
        {
            var kb = Keyboard.current;
            if (kb == null || !kb.escapeKey.wasPressedThisFrame) return;

            if (_showSettingsModal)
            {
                SaveSettingsAndClose();
                return;
            }

            if (_showLearnedSkillsModal || _showStageSelectModal || _showLoreModal || _showTutorialModal || _showCreditsModal || _showBattleInfo)
            {
                CloseAllModals();
                PlaySfx("ui_select");
                return;
            }

            if (_screenState != AppScreenState.MainMenu)
            {
                TogglePause();
            }
        }

        private void HandleCutsceneShortcuts()
        {
            var kb = Keyboard.current;
            if (kb == null || _isPaused || HasUtilityModal || !HasActiveDialogue) return;

            if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)
            {
                AdvanceOrCompleteCutscene();
                return;
            }
            if (_cutscene.IsLineComplete && _dialogueRunner.Current.Choices.Count > 0)
            {
                if (kb.digit1Key.wasPressedThisFrame) ChooseCutsceneOption(0);
                else if (kb.digit2Key.wasPressedThisFrame) ChooseCutsceneOption(1);
                else if (kb.digit3Key.wasPressedThisFrame) ChooseCutsceneOption(2);
            }
        }

        private void HandleGameplayShortcuts(bool modalOpen)
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.kKey.wasPressedThisFrame && !_showSettingsModal)
            {
                ToggleLearnedSkillsModal();
                return;
            }

            if (kb.iKey.wasPressedThisFrame && !_showSettingsModal)
            {
                if (_showBattleInfo) CloseUtilityModal();
                else OpenBattleInfo();
                return;
            }

            if (modalOpen) return;

            if (_session.State.Turn.Phase == TurnPhase.Duel)
            {
                if (kb.hKey.wasPressedThisFrame) ToggleDuelHint();
                if (kb.rKey.wasPressedThisFrame) ExecuteRewind();
                if (kb.digit1Key.wasPressedThisFrame) TryExecuteDuelOptionByIndex(0);
                if (kb.digit2Key.wasPressedThisFrame) TryExecuteDuelOptionByIndex(1);
                if (kb.digit3Key.wasPressedThisFrame) TryExecuteDuelOptionByIndex(2);
                return;
            }

            if (kb.gKey.wasPressedThisFrame) SetCommandMode(PlayerCommandMode.Move);
            if (kb.sKey.wasPressedThisFrame) SetCommandMode(PlayerCommandMode.Attack);
            if (kb.eKey.wasPressedThisFrame) SetCommandMode(PlayerCommandMode.Skill3);
            if (kb.digit1Key.wasPressedThisFrame) SetCommandMode(PlayerCommandMode.Skill1);
            if (kb.digit2Key.wasPressedThisFrame) SetCommandMode(PlayerCommandMode.Skill2);
            if (kb.digit3Key.wasPressedThisFrame) SetCommandMode(PlayerCommandMode.Skill3);
            if (kb.dKey.wasPressedThisFrame) ExecuteGuard();
            if (kb.rKey.wasPressedThisFrame) ExecuteRewind();
            if (kb.xKey.wasPressedThisFrame) LoadStage(_currentStageId, playIntro: false);
            if (kb.spaceKey.wasPressedThisFrame) ExecuteEndTurn();
        }

        private void TryExecuteDuelOptionByIndex(int index)
        {
            var duel = _session?.State?.Duel;
            var player = _session?.State?.Units?.Player;
            if (duel == null || !duel.IsActive || player == null) return;

            var options = duel.GetOptions();
            if (index >= 0 && index < options.Count)
            {
                _session.TryExecute(ActionRequest.ClashSkill(player.Id, options[index].SkillId));
            }
        }

        private void SetCommandMode(PlayerCommandMode mode)
        {
            _cmdMode = mode;
            _inspectedCoord = GridCoord.None;
            RefreshValidTargets();
            RefreshHoverPreviews();
            PlaySfx("ui_select");
        }

        private void UpdateBoardHoverAndClick()
        {
            var mouse = Mouse.current;
            if (mouse == null || _mainCam == null) return;

            Vector2 mpos = mouse.position.ReadValue();
            Vector2 ui = BattleHudView.ScreenToUi(new Vector2(mpos.x, Screen.height - mpos.y), Screen.width, Screen.height);
            if (!BattleHudView.BoardRect.Contains(ui))
            {
                _hoverCoord = GridCoord.None;
                _previewPathCells.Clear();
                _aoePreviewCells.Clear();
                return;
            }

            Vector3 world = _mainCam.ScreenToWorldPoint(new Vector3(mpos.x, mpos.y, 10f));
            int gx = Mathf.RoundToInt(world.x);
            int gy = Mathf.RoundToInt(world.y);
            var coord = new GridCoord(gx, gy);

            if (_session.State.Grid.InBounds(coord))
            {
                _inspectedCoord = coord;
                if (_hoverCoord != coord)
                {
                    _hoverCoord = coord;
                    RefreshHoverPreviews();
                }
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    OnCellClicked(coord);
                }
            }
            else
            {
                _hoverCoord = GridCoord.None;
                _previewPathCells.Clear();
                _aoePreviewCells.Clear();
            }
        }

        private void OnCellClicked(GridCoord coord)
        {
            var state = _session.State;
            var player = state.Units.Player;
            if (player == null || !player.IsAlive || state.Turn.Phase != TurnPhase.Player) return;

            var unitAtCell = state.Units.At(coord);
            if (_cmdMode == PlayerCommandMode.Move && unitAtCell != null && unitAtCell.Faction == UnitFaction.Enemy)
            {
                var atkReq = ActionRequest.Attack(player.Id, coord);
                if (_validator.Validate(atkReq, state).IsValid)
                {
                    _cmdMode = PlayerCommandMode.Attack;
                }
            }

            ActionRequest req;
            switch (_cmdMode)
            {
                case PlayerCommandMode.Move:
                    req = ActionRequest.Move(player.Id, coord);
                    break;
                case PlayerCommandMode.Attack:
                    req = ActionRequest.Attack(player.Id, coord);
                    break;
                case PlayerCommandMode.Skill1:
                    req = ActionRequest.Skill(player.Id, PlayerActiveSkills[0], coord);
                    break;
                case PlayerCommandMode.Skill2:
                    req = ActionRequest.Skill(player.Id, PlayerActiveSkills[1], coord);
                    break;
                case PlayerCommandMode.Skill3:
                    req = ActionRequest.Skill(player.Id, PlayerActiveSkills[2], coord);
                    break;
                default:
                    req = ActionRequest.Move(player.Id, coord);
                    break;
            }

            var val = _validator.Validate(req, state);
            if (!val.IsValid)
            {
                _combatBannerText = $"Không thể thực hiện tại ({coord.X},{coord.Y}): {val.Message} ({val.Error})";
                PlaySfx("ui_select");
                return;
            }

            var res = _session.TryExecute(req);
            if (res.Success)
            {
                if (_cmdMode == PlayerCommandMode.Move && player.HasMovedThisTurn && !player.HasActedThisTurn)
                {
                    _cmdMode = PlayerCommandMode.Skill1;
                }
                RefreshValidTargets();
                RefreshHoverPreviews();
            }
            else
            {
                _combatBannerText = $"Lệnh thất bại: {res.Message}";
            }
        }

        private void ExecuteGuard()
        {
            var player = _session.State.Units.Player;
            if (player == null || _session.State.Turn.Phase != TurnPhase.Player) return;
            var res = _session.TryExecute(ActionRequest.Guard(player.Id));
            if (res.Success)
            {
                _combatBannerText = "Kẻ Lang Thang dựng Hộ Kiếm (Guard: giảm 80% sát thương nhận vào trong 1 lượt)!";
                RefreshValidTargets();
                RefreshHoverPreviews();
            }
            else
            {
                _combatBannerText = $"Không thể Guard: {res.Message}";
            }
        }

        private void ExecuteRewind()
        {
            if (_session?.State?.Snapshots != null && _session.State.Snapshots.CanRewind)
            {
                _session.State.Snapshots.Rewind();
            }
            else
            {
                _combatBannerText = "Chưa có checkpoint để tua ngược!";
            }
        }

        private void ExecuteEndTurn()
        {
            if (_session.State.Turn.Phase != TurnPhase.Player) return;
            PlaySfx("ui_confirm");
            _enemyBeatTimer = 0.55f;
            _session.EndTurn();
            _cmdMode = PlayerCommandMode.Move;
            RefreshValidTargets();
            RefreshHoverPreviews();
        }

        private void UpdateTileOverlays()
        {
            var state = _session.State;
            bool shiftHeld = Keyboard.current != null && Keyboard.current.shiftKey.isPressed;
            bool showDanger = _options.ShowDangerZoneWarning || shiftHeld;
            var dangerSet = showDanger
                ? new HashSet<GridCoord>(state.Telegraph.DangerCells)
                : new HashSet<GridCoord>();
            float pulse = 0.65f + 0.35f * Mathf.Sin(Time.time * 5.5f);

            foreach (var kv in _overlayRenderers)
            {
                var coord = kv.Key;
                var sr = kv.Value;
                if (sr == null) continue;

                bool isHover = coord == _hoverCoord;
                bool isAoe = _aoePreviewCells.Contains(coord);
                bool isPath = _previewPathCells.Contains(coord);
                bool isValid = _validTargetCells.Contains(coord);
                bool isDanger = dangerSet.Contains(coord);

                if (isAoe)
                {
                    sr.color = isHover
                        ? new Color(1f, 0.88f, 0.35f, 0.95f)
                        : new Color(0.86f, 0.26f, 1.0f, 0.88f * pulse);
                }
                else if (isHover)
                {
                    sr.color = new Color(1f, 0.88f, 0.32f, 0.92f);
                }
                else if (isPath && _cmdMode == PlayerCommandMode.Move)
                {
                    sr.color = new Color(0.32f, 1f, 0.78f, 0.88f);
                }
                else if (isValid && _cmdMode == PlayerCommandMode.Move)
                {
                    sr.color = isDanger
                        ? new Color(1f, 0.55f, 0.22f, 0.82f)
                        : new Color(0.25f, 0.75f, 1f, 0.78f);
                }
                else if (isValid)
                {
                    sr.color = new Color(0.78f, 0.38f, 1f, 0.82f);
                }
                else if (isDanger)
                {
                    sr.color = new Color(1f, 0.18f, 0.20f, 0.75f * pulse);
                }
                else
                {
                    sr.color = _options.ShowGridOverlay
                        ? new Color(0.78f, 0.82f, 0.78f, 0.35f)
                        : new Color(0f, 0f, 0f, 0f);
                }
            }
        }

        private void CheckDialogueFinished()
        {
            if (_dialogueRunner == null) return;
            if (!_dialogueRunner.IsFinished)
            {
                _cutscene.ShowNode(_dialogueRunner.Current, PlaySfx, TriggerCameraShake);
                return;
            }
            StageResult ending = _dialogueRunner.Ending;
            _dialogueRunner = null;
            if (ending == StageResult.None) _cutscene.Reset();
            else _cutscene.HoldScene();
            _screenState = AppScreenState.Playing;
            if (ending != StageResult.None) _session.State.Turn.FinishStage(ending);
            UpdateBoardVisibility();
        }

        private void InitStyles()
        {
            if (_stylesInitialized && _panelStyle?.normal.background != null) return;
            _hud ??= new BattleHudView(_modals);
            _stylesInitialized = true;
            _panelStyle = _hud.PanelStyle;
            _subPanelStyle = _modals.CardStyle;
            _headerStyle = _hud.Heading;
            _labelStyle = _hud.Body;
            _mutedLabelStyle = _hud.Muted;
            _boldLabelStyle = _hud.Bold;
            _centerBoldStyle = new GUIStyle(_boldLabelStyle) { alignment = TextAnchor.MiddleCenter };
            _centerBoldStyle.normal.textColor = new Color(0.97f, 0.95f, 0.88f);
            _phase2BannerStyle = new GUIStyle(_modals.TitleStyle) { fontSize = 30, alignment = TextAnchor.MiddleCenter };
            _popupStyle = new GUIStyle(_boldLabelStyle) { fontSize = 15, alignment = TextAnchor.MiddleCenter };
            _btnStyle = new GUIStyle(_hud.ButtonStyle) { alignment = TextAnchor.MiddleLeft };
            _activeBtnStyle = new GUIStyle(_hud.ActiveButtonStyle) { alignment = TextAnchor.MiddleLeft };
            _centerBtnStyle = new GUIStyle(_hud.ButtonStyle);
            _centerActiveBtnStyle = new GUIStyle(_hud.ActiveButtonStyle);
            _badgeWinStyle = _hud.Badge(new Color(0.16f, 0.31f, 0.23f));
            _badgeDrawStyle = _hud.Badge(new Color(0.34f, 0.28f, 0.15f));
            _badgeLoseStyle = _hud.Badge(new Color(0.34f, 0.15f, 0.14f));
            _badgeInfoStyle = _hud.Badge(new Color(0.14f, 0.23f, 0.23f));
            _smallBadgeStyle = new GUIStyle(_badgeDrawStyle) { fontSize = 10 };
        }

        private static void DrawRect(Rect rect, Color col)
        {
            Color prev = GUI.color;
            GUI.color = col;
            GUI.DrawTexture(rect, ArtCatalog.WhiteTex);
            GUI.color = prev;
        }

        private void OnGUI()
        {
            InitStyles();

            var prevMatrix = GUI.matrix;
            bool wasEnabled = GUI.enabled;
            GUI.matrix = CalculateMenuMatrix();

            if (_screenState == AppScreenState.MainMenu)
            {
                GUI.matrix = CalculateMenuMatrix();
                bool menuSubModal = _showStageSelectModal || _showLearnedSkillsModal || _showSettingsModal ||
                                    _showLoreModal || _showTutorialModal || _showCreditsModal;
                GUI.enabled = wasEnabled && !menuSubModal;
                DrawMainMenuScreen();
                GUI.enabled = wasEnabled;

                DrawActiveUtilityModals();

                GUI.matrix = prevMatrix;
                return;
            }

            if (_session?.State == null)
            {
                GUI.matrix = prevMatrix;
                return;
            }

            bool isTransitioning = _transitionTimer > 0f;
            bool hasOverlayModal = _isPaused || _showSettingsModal || _showLearnedSkillsModal ||
                                   _showLoreModal || _showTutorialModal || _showCreditsModal || _showBattleInfo;
            _hud.Backing(_screenState == AppScreenState.Playing && !_session.State.Duel.IsActive);
            GUI.enabled = wasEnabled && !isTransitioning && !hasOverlayModal &&
                (HasActiveDialogue || !_session.State.IsOver);

            if (HasActiveDialogue)
            {
                _cutscene.Draw(
                    _dialogueRunner,
                    _session.Knowledge,
                    _modals,
                    AdvanceOrCompleteCutscene,
                    ChooseCutsceneOption,
                    SkipCutscene,
                    TogglePause,
                    DialogueWidth);
            }
            else if ((_session.State.Result == StageResult.EndingA || _session.State.Result == StageResult.EndingB) &&
                     _cutscene.Scene != null)
            {
                _cutscene.DrawEndingBackdrop(_modals, DialogueWidth);
            }
            else
            {
                if (_session.State.Duel.IsActive)
                {
                    DrawDuelScreen();
                }
                else
                {
                    DrawBoardWorldLabels();
                    DrawLeftHudPanel();
                    DrawCombatLogStrip();
                }

                DrawTopBar();

            }

            GUI.enabled = wasEnabled;
            var gameplayMatrix = GUI.matrix;
            GUI.matrix = CalculateMenuMatrix();
            if (_isPaused && !(_showSettingsModal || _showLearnedSkillsModal || _showLoreModal || _showTutorialModal || _showCreditsModal || _showBattleInfo))
            {
                DrawPauseModal();
            }

            DrawActiveUtilityModals();
            if (CanShowStageResult && !hasOverlayModal) DrawStageResultModal();
            GUI.matrix = gameplayMatrix;

            if (isTransitioning)
            {
                DrawPhase2TransitionOverlay();
            }

            GUI.matrix = prevMatrix;
        }

        private static float DialogueWidth => Mathf.Max(UiW, Screen.width * UiH / Mathf.Max(1, Screen.height));

        private static Matrix4x4 CalculateMenuMatrix()
        {
            float scale = Mathf.Min(Screen.width / UiW, Screen.height / UiH);
            var origin = new Vector3((Screen.width - UiW * scale) * 0.5f, (Screen.height - UiH * scale) * 0.5f, 0f);
            return Matrix4x4.TRS(origin, Quaternion.identity, Vector3.one * scale);
        }

        private void DrawActiveUtilityModals()
        {
            if (_showStageSelectModal) DrawStageSelectModal();
            if (_showLearnedSkillsModal) DrawLearnedSkillsModal();
            if (_showLoreModal) DrawLoreModal();
            if (_showTutorialModal) DrawTutorialModal();
            if (_showCreditsModal) DrawCreditsModal();
            if (_showSettingsModal) DrawSettingsModal();
            if (_showBattleInfo) DrawBattleInfoModal();
        }

        private void DrawMainMenuScreen()
        {
            _mainMenu.DrawBackdrop(_menuAnimTime);
            const float x = 88f;
            const float width = 360f;
            float y = 337f;

            if (_hasActiveRun)
            {
                if (_mainMenu.Button(new Rect(x, y, width, 44f), "Tiếp tục hành trình", "menu_continue", primary: true))
                {
                    ResumeActiveRunFromMenu();
                    return;
                }
                y += 52f;
            }

            string startLabel = _hasActiveRun ? "Hành trình mới" : "Bắt đầu hành trình";
            if (_mainMenu.Button(new Rect(x, y, width, 44f), startLabel, "menu_new", primary: !_hasActiveRun))
            {
                StartNewGame();
                return;
            }
            y += 52f;

            if (_mainMenu.Button(new Rect(x, y, width, 44f), "Chọn ải", "menu_stages"))
            {
                CloseAllModals();
                _selectedMenuStageIndex = Mathf.Max(0, Array.IndexOf(StageIds, _currentStageId));
                _stageDetailScroll = Vector2.zero;
                _showStageSelectModal = true;
                PlaySfx("ui_select");
            }
            y += 52f;

            int knownCount = _session?.Knowledge?.KnownBossSkillCount ?? 0;
            if (_mainMenu.Button(new Rect(x, y, width, 44f), $"Chiêu đã học ({knownCount})", "menu_codex"))
            {
                ToggleLearnedSkillsModal();
            }
            y += 52f;

            if (_mainMenu.Button(new Rect(x, y, width, 44f), "Cài đặt", "menu_settings"))
            {
                CloseAllModals();
                _showSettingsModal = true;
                PlaySfx("ui_select");
            }

            if (_mainMenu.Button(new Rect(x, 604f, 100f, 30f), "Cốt truyện", "menu_lore", compact: true))
                ToggleLoreModal();
            if (_mainMenu.Button(new Rect(x + 114f, 604f, 100f, 30f), "Hướng dẫn", "menu_help", compact: true))
                ToggleTutorialModal();
            if (_mainMenu.Button(new Rect(x + 228f, 604f, 126f, 30f), "Nhóm thực hiện", "menu_credits", compact: true))
                ToggleCreditsModal();
            if (_mainMenu.Button(new Rect(x, 643f, 126f, 30f), "Thoát game", "menu_quit", compact: true))
                QuitGame();
        }

        private void DrawStageSelectModal()
        {
            Rect modal = new Rect(140f, 48f, 1000f, 624f);
            if (_modals.BeginWindow(modal, "HÀNH TRÌNH · NĂM VÙNG ĐẤT", "Chọn ải chiến đấu",
                "Mỗi vùng đất là một câu đố. Chọn ải để xem địa hình và đối thủ."))
            {
                CloseUtilityModal();
                return;
            }
            var stages = StageCatalog.All();
            _selectedMenuStageIndex = Mathf.Clamp(_selectedMenuStageIndex, 0, stages.Count - 1);
            Rect body = _modals.Content(modal);
            for (int i = 0; i < stages.Count; i++)
            {
                var stage = stages[i];
                Rect row = new Rect(body.x, body.y + i * 84f, 438f, 74f);
                if (_modals.SelectableCard(row, _selectedMenuStageIndex == i))
                {
                    _selectedMenuStageIndex = i;
                    _stageDetailScroll = Vector2.zero;
                    PlaySfx("ui_select");
                }
                _modals.Landscape(new Rect(row.x + 10f, row.y + 9f, 70f, 56f), ArtCatalog.GetEnvironmentSprite(stage.Id));
                GUI.Label(new Rect(row.x + 94f, row.y + 7f, 310f, 17f),
                    _selectedMenuStageIndex == i ? $"ẢI {i + 1:00} · ĐANG CHỌN" : $"ẢI {i + 1:00}", _modals.Kicker);
                string name = stage.DisplayName;
                int colon = name.IndexOf(':');
                if (colon >= 0) name = name.Substring(colon + 1).Trim();
                int dimensions = name.LastIndexOf(" (", StringComparison.Ordinal);
                if (dimensions > 0) name = name.Substring(0, dimensions);
                GUI.Label(new Rect(row.x + 94f, row.y + 25f, 330f, 24f), name, _modals.Heading);
                GUI.Label(new Rect(row.x + 94f, row.y + 49f, 310f, 18f),
                    $"{stage.Width} × {stage.Height} ô   ·   {stage.TurnLimit} lượt", _modals.Small);
            }

            var selected = stages[_selectedMenuStageIndex];
            Rect detail = new Rect(body.x + 462f, body.y, body.width - 462f, body.height);
            _modals.Card(detail);
            _modals.Landscape(new Rect(detail.x + 12f, detail.y + 12f, detail.width - 24f, 142f),
                ArtCatalog.GetEnvironmentSprite(selected.Id));
            var boss = selected.Spawns.Count > 0 ? selected.Spawns[0].Definition : null;
            if (boss != null)
            {
                _modals.Card(new Rect(detail.x + 17f, detail.y + 165f, 58f, 58f));
                GUI.DrawTexture(new Rect(detail.x + 21f, detail.y + 169f, 50f, 50f),
                    ArtCatalog.GetPortrait(boss.PortraitId), ScaleMode.ScaleToFit);
                GUI.Label(new Rect(detail.x + 88f, detail.y + 164f, detail.width - 106f, 28f), boss.DisplayName, _modals.Heading);
                GUI.Label(new Rect(detail.x + 88f, detail.y + 197f, detail.width - 106f, 22f),
                    $"HP {boss.MaxHp}   ·   ATK {boss.Attack}   ·   Giáp {boss.Armor}", _modals.Muted);
            }
            _modals.Divider(new Rect(detail.x + 20f, detail.y + 235f, detail.width - 40f, 1f));
            GUI.Label(new Rect(detail.x + 20f, detail.y + 247f, detail.width - 40f, 24f), "Thử thách địa hình", _modals.Heading);
            Rect view = new Rect(detail.x + 20f, detail.y + 279f, detail.width - 40f, detail.height - 291f);
            string puzzle = StageCatalog.GetPuzzleDescription(selected.Id);
            float textWidth = view.width - 18f;
            float textHeight = _modals.Body.CalcHeight(new GUIContent(puzzle), textWidth);
            _stageDetailScroll = _modals.BeginScroll(view, _stageDetailScroll, new Rect(0, 0, textWidth, textHeight + 8f));
            GUI.Label(new Rect(0, 0, textWidth, textHeight), puzzle, _modals.Body);
            _modals.EndScroll();

            _modals.Footer(modal, "");
            if (_modals.Button(new Rect(modal.x + 32f, modal.yMax - 49f, 144f, 36f), "Trở lại [ESC]")) CloseUtilityModal();
            if (_modals.Button(new Rect(modal.xMax - 214f, modal.yMax - 49f, 182f, 36f), $"Bắt đầu ải {_selectedMenuStageIndex + 1}", true))
                SelectStageFromMenu(selected.Id);
        }

        private void DrawLoreModal()
        {
            Rect modal = new Rect(200f, 48f, 880f, 624f);
            if (_modals.BeginWindow(modal, "CỐT TRUYỆN · BA HỒI", "Biên niên sử Oakhaven",
                "Kẻ Lang Thang, Dũng Giả và lời nguyền thời gian."))
            {
                CloseUtilityModal();
                return;
            }
            var acts = DialogueCatalog.GetThreeActsLore();
            Rect view = _modals.Content(modal);
            float width = view.width - 20f;
            float height = 4f;
            for (int i = 0; i < acts.Count; i++) height += _modals.TextCardHeight(width, acts[i].Title, acts[i].Content) + 14f;
            _loreScroll = _modals.BeginScroll(view, _loreScroll, new Rect(0, 0, width, height));
            float y = 2f;
            for (int i = 0; i < acts.Count; i++)
            {
                float cardHeight = _modals.TextCardHeight(width, acts[i].Title, acts[i].Content);
                _modals.TextCard(new Rect(0, y, width, cardHeight), acts[i].Title, acts[i].Content);
                y += cardHeight + 14f;
            }
            _modals.EndScroll();
            _modals.Footer(modal, "Cuộn để đọc tiếp câu chuyện.");
            if (_modals.CloseButton(modal)) CloseUtilityModal();
        }

        private void DrawTutorialModal()
        {
            Rect modal = new Rect(200f, 48f, 880f, 624f);
            if (_modals.BeginWindow(modal, "CẨM NANG CHIẾN ĐẤU", "Hướng dẫn hành trình",
                "Đọc địa hình, ghi nhớ chiêu thức và tìm lời giải cho mỗi trận đấu."))
            {
                CloseUtilityModal();
                return;
            }
            var sections = new (string Title, string Body)[]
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
            Rect view = _modals.Content(modal);
            float width = view.width - 20f;
            float height = 4f;
            foreach (var section in sections) height += _modals.TextCardHeight(width, section.Title, section.Body) + 14f;
            _tutorialScroll = _modals.BeginScroll(view, _tutorialScroll, new Rect(0, 0, width, height));
            float y = 2f;
            foreach (var section in sections)
            {
                float cardHeight = _modals.TextCardHeight(width, section.Title, section.Body);
                _modals.TextCard(new Rect(0, y, width, cardHeight), section.Title, section.Body);
                y += cardHeight + 14f;
            }
            _modals.EndScroll();
            _modals.Footer(modal, "Cuộn để xem đầy đủ cơ chế và phím tắt.");
            if (_modals.CloseButton(modal, "Đã hiểu [ESC]")) CloseUtilityModal();
        }

        private void DrawCreditsModal()
        {
            Rect modal = new Rect(220f, 48f, 840f, 624f);
            if (_modals.BeginWindow(modal, "BEHIND THE HERO · ĐỒ ÁN PHÁT TRIỂN GAME", "Nhóm thực hiện",
                "Nhóm 10 · Lớp 65CNTT · Trường Đại học Thủy Lợi"))
            {
                CloseUtilityModal();
                return;
            }
            var members = new (string Role, string Name, string Id, string Work)[]
            {
                ("01 · KIẾN TRÚC & LUẬT CHƠI", "Ngô Quý Kiên", "2351060457", "Core · Ma trận cân bằng\nVòng đấu Duel"),
                ("02 · TÌM ĐƯỜNG & THỜI GIAN", "Nguyễn Tuấn Kiệt", "2351060458", "A* Pathfinding · AI Telegraph\nRunKnowledge · Rewind"),
                ("03 · MỸ THUẬT & GIAO DIỆN", "Nguyễn Xuân Lăng", "2351060459", "Spritesheet · Tileset · VFX\n5 ải giải đố · UI / Cutscene"),
                ("04 · CỐT TRUYỆN & ÂM THANH", "Phạm Thị Huyền Linh", "2351060460", "Kịch bản ba hồi · Hai kết thúc\nHệ thống âm thanh")
            };
            Rect body = _modals.Content(modal);
            float width = (body.width - 18f) * 0.5f;
            for (int i = 0; i < members.Length; i++)
            {
                Rect card = new Rect(body.x + (i % 2) * (width + 18f), body.y + (i / 2) * 157f, width, 141f);
                _modals.Card(card);
                GUI.Label(new Rect(card.x + 18f, card.y + 12f, card.width - 36f, 18f), members[i].Role, _modals.Kicker);
                GUI.Label(new Rect(card.x + 18f, card.y + 35f, card.width - 36f, 28f), members[i].Name, _modals.Heading);
                GUI.Label(new Rect(card.x + 18f, card.y + 65f, card.width - 36f, 18f), $"MSSV  {members[i].Id}", _modals.Small);
                GUI.Label(new Rect(card.x + 18f, card.y + 93f, card.width - 36f, 42f), members[i].Work, _modals.Body);
            }
            _modals.Divider(new Rect(body.x + 8f, body.y + 320f, body.width - 16f, 1f));
            GUI.Label(new Rect(body.x + 8f, body.y + 337f, body.width - 16f, 20f), "TÀI NGUYÊN & CÔNG CỤ THAM KHẢO", _modals.Kicker);
            GUI.Label(new Rect(body.x + 8f, body.y + 365f, body.width - 16f, 26f),
                "Kenney Tiny Dungeon / Pixel UI   ·   0x72 Dungeon Tileset", _modals.Muted);
            _modals.Footer(modal, "Cảm ơn bạn đã bước vào hành trình này.");
            if (_modals.CloseButton(modal)) CloseUtilityModal();
        }

        private void CloseUtilityModal()
        {
            CloseAllModals();
            PlaySfx("ui_select");
        }

        public void OpenBattleInfo(int tab = 0)
        {
            CloseAllModals();
            _showBattleInfo = true;
            _battleInfoTab = Mathf.Clamp(tab, 0, 2);
            _battleInfoScroll = Vector2.zero;
            PlaySfx("ui_select");
        }

        private (string Title, string Body) GetTacticalInformation()
        {
            var state = _session.State;
            if (_inspectedCoord.IsValid && state.Grid.InBounds(_inspectedCoord))
            {
                var cell = state.Grid.Get(_inspectedCoord);
                var terrain = TerrainCatalog.Get(cell.Terrain);
                string extra = cell.TurnsUntilCollapse > 0 ? $"\n\nSàn sẽ sập sau {cell.TurnsUntilCollapse} lượt." : "";
                if (cell.IsHazard) extra += $"\n\nSát thương địa hình: {cell.HazardDamagePerTurn} HP cuối lượt.";
                return ($"Ô ({_inspectedCoord.X}, {_inspectedCoord.Y}) · {terrain.DisplayName}", terrain.TacticalDescription + extra);
            }
            return ("Lệnh đang chọn", GetSelectedCommandTip());
        }

        private static string StatusSummary(UnitState unit)
        {
            if (unit == null || unit.Statuses.Count == 0) return "Không có hiệu ứng";
            var names = new List<string>();
            foreach (var status in unit.Statuses.Effects)
                names.Add($"{status.Id.Value} ({unit.Statuses.GetRemaining(status.Id)}T)");
            return string.Join(", ", names);
        }

        private void DrawBattleInfoModal()
        {
            var state = _session.State;
            Rect modal = new Rect(190f, 48f, 900f, 624f);
            if (_modals.BeginWindow(modal, "SỔ TAY CHIẾN TRƯỜNG", "Thông tin chiến trận", state.Stage.DisplayName))
            {
                CloseUtilityModal();
                return;
            }
            Rect body = _modals.Content(modal);
            string[] tabs = { "Mục tiêu", "Địa hình & lệnh", $"Nhật ký ({_combatLog.Count})" };
            for (int i = 0; i < tabs.Length; i++)
                if (_modals.Button(new Rect(body.x + i * 200f, body.y, 188f, 32f), tabs[i], _battleInfoTab == i))
                { _battleInfoTab = i; _battleInfoScroll = Vector2.zero; }

            var entries = new List<(string Title, string Body)>();
            if (_battleInfoTab == 0)
            {
                entries.Add(("Mục tiêu của ải", StageCatalog.GetPuzzleDescription(_currentStageId)));
                if (state.Units.Boss is UnitState boss)
                    entries.Add((boss.Definition.DisplayName,
                        $"HP {boss.Hp}/{boss.MaxHp} · ATK {boss.Definition.Attack} · Giáp {boss.Definition.Armor}\nHiệu ứng: {StatusSummary(boss)}"));
                if (state.Units.Player is UnitState player)
                    entries.Add(("Kẻ Lang Thang", $"HP {player.Hp}/{player.MaxHp} · AP {player.ActionPoints}/{state.Rules.ApPerTurn}\nHiệu ứng: {StatusSummary(player)}\nVòng lặp: {state.Knowledge.Deaths} · Chiêu Boss đã học: {state.Knowledge.KnownBossSkillCount}"));
                if (!string.IsNullOrWhiteSpace(_combatBannerText)) entries.Add(("Diễn biến hiện tại", _combatBannerText));
            }
            else if (_battleInfoTab == 1)
            {
                var tactical = GetTacticalInformation();
                entries.Add(tactical);
                entries.Add(("Thao tác đang chọn", GetSelectedCommandTip()));
                entries.Add(("Đọc vùng nguy hiểm", "Ô đỏ là vùng Boss chuẩn bị tấn công. Tận dụng địa hình che tầm nhìn, né telegraph và quan sát số lượt còn lại trước khi sàn nứt sập."));
            }
            else
                entries.Add(("Diễn biến trong ải", _combatLog.Count == 0 ? "Chưa có sự kiện chiến đấu." : string.Join("\n\n", _combatLog)));

            Rect view = new Rect(body.x, body.y + 46f, body.width, body.height - 46f);
            float width = view.width - 20f;
            float height = 4f;
            foreach (var entry in entries) height += _modals.TextCardHeight(width, entry.Title, entry.Body) + 12f;
            _battleInfoScroll = _modals.BeginScroll(view, _battleInfoScroll, new Rect(0, 0, width, height));
            float y = 2f;
            foreach (var entry in entries)
            {
                float h = _modals.TextCardHeight(width, entry.Title, entry.Body);
                _modals.TextCard(new Rect(0, y, width, h), entry.Title, entry.Body);
                y += h + 12f;
            }
            _modals.EndScroll();
            _modals.Footer(modal, "Cuộn để đọc đầy đủ · [I] mở thông tin · [ESC] trở lại");
            if (_modals.CloseButton(modal)) CloseUtilityModal();
        }

        private void DrawTopBar()
        {
            var state = _session.State;
            bool inDuel = state.Duel.IsActive;
            Rect panel = inDuel ? new Rect(12f, 12f, 1256f, 100f) : BattleHudView.HeaderPanel;
            _hud.Panel(panel);
            if (_options.ShowDevStageBar)
            {
                for (int i = 0; i < StageIds.Length; i++)
                    if (_hud.Button(new Rect(panel.x + 18f + i * 58f, 23f, 52f, 26f), $"Ải {i + 1}", _currentStageId == StageIds[i]))
                    { LoadStage(StageIds[i], playIntro: true); return; }
            }
            else GUI.Label(new Rect(panel.x + 18f, panel.y + 11f, panel.width - 488f, 24f), state.Stage.DisplayName, _hud.Heading);
            float x = panel.xMax - 460f;
            int known = state.Knowledge?.KnownBossSkillCount ?? 0;
            if (_hud.Button(new Rect(x, 23f, 92f, 26f), $"Chiêu ({known})")) ToggleLearnedSkillsModal();
            if (_hud.Button(new Rect(x + 98f, 23f, 74f, 26f), "Rewind")) ExecuteRewind();
            if (_hud.Button(new Rect(x + 178f, 23f, 82f, 26f), "Chơi lại")) { LoadStage(_currentStageId, playIntro: false); return; }
            if (_hud.Button(new Rect(x + 266f, 23f, 84f, 26f), "Cài đặt"))
            { CloseAllModals(); _showSettingsModal = true; PlaySfx("ui_select"); }
            if (_hud.Button(new Rect(x + 356f, 23f, 86f, 26f), "Tạm dừng")) TogglePause();

            var boss = state.Units.Boss;
            if (boss != null)
            {
                _hud.Portrait(new Rect(panel.x + 18f, 57f, 42f, 42f), ArtCatalog.GetPortrait(boss.Definition.PortraitId));
                float nameX = panel.x + 70f;
                float width = inDuel ? 500f : 396f;
                GUI.Label(new Rect(nameX, 53f, width, 23f), boss.Definition.DisplayName, _hud.Bold);
                Rect hp = new Rect(nameX, 82f, width, 14f);
                _hud.Meter(hp, boss.Hp, boss.MaxHp, BattleHudView.BossHealth,
                    inDuel ? -1f : state.Rules.Phase2Threshold);
                GUI.Label(new Rect(hp.x, hp.y - 1f, hp.width, 16f), $"{boss.Hp} / {boss.MaxHp} HP", _centerBoldStyle);
                if (!inDuel) GUI.Label(new Rect(nameX, 98f, width, 11f), "Vạch đồng: ngưỡng Duel 70%", _hud.Small);
            }
            float infoX = inDuel ? 654f : 786f;
            string phase = inDuel ? $"DUEL · VÒNG {state.Duel.State.Round}" : $"BÀN CỜ · LƯỢT {state.Turn.TurnIndex}/{state.Stage.TurnLimit}";
            GUI.Label(new Rect(infoX, 55f, 350f, 17f), phase, _modals.Kicker);
            string notice = _enemyBeatTimer > 0f ? "Boss vừa thực thi đòn đánh. Hãy quan sát địa hình và telegraph tiếp theo." : _combatBannerText;
            GUI.Label(new Rect(infoX, 76f, 350f, 30f), notice, _hud.Muted);
            if (_hud.Button(new Rect(panel.xMax - 114f, 64f, 96f, 32f), "Thông tin [I]")) OpenBattleInfo();
        }

        private static string FormatUnitStatusTags(UnitState unit)
        {
            if (unit == null || unit.Statuses.Count == 0) return string.Empty;
            var list = new List<string>();
            foreach (var st in unit.Statuses.Effects)
            {
                list.Add($"{st.Id.Value.ToUpperInvariant()}({unit.Statuses.GetRemaining(st.Id)}T)");
            }
            return " · " + string.Join(", ", list);
        }

        private void DrawLeftHudPanel()
        {
            var state = _session.State;
            var player = state.Units.Player;
            _hud.Panel(BattleHudView.PlayerPanel);
            GUI.Label(new Rect(28f, 24f, 240f, 16f), "NGƯỜI LỮ HÀNH", _modals.Kicker);
            GUI.Label(new Rect(28f, 43f, 240f, 28f), "Kẻ Lang Thang", _hud.Title);
            _hud.Portrait(new Rect(28f, 79f, 64f, 64f), ArtCatalog.GetPortrait("wanderer"));
            if (player != null)
            {
                GUI.Label(new Rect(104f, 77f, 166f, 20f), $"ATK {player.Definition.Attack}  ·  Giáp {player.Definition.Armor}", _hud.Small);
                Rect hp = new Rect(104f, 101f, 166f, 17f);
                _hud.Meter(hp, player.Hp, player.MaxHp, BattleHudView.PlayerHealth);
                GUI.Label(hp, $"{player.Hp} / {player.MaxHp}", _centerBoldStyle);
                _hud.ActionPoints(new Rect(104f, 123f, 166f, 22f), player.ActionPoints, state.Rules.ApPerTurn);
            }
            _hud.Rule(new Rect(28f, 155f, 244f, 1f));
            GUI.Label(new Rect(28f, 163f, 116f, 19f), $"Lượt {state.Turn.TurnIndex} / {state.Stage.TurnLimit}", _hud.Bold);
            GUI.Label(new Rect(154f, 164f, 118f, 18f), state.Turn.Phase == TurnPhase.Player ? "Đến lượt bạn" : "Boss hành động", _hud.Small);
            GUI.Label(new Rect(28f, 184f, 244f, 15f), StatusSummary(player), _hud.Small);

            _hud.Panel(BattleHudView.CommandsPanel);
            GUI.Label(new Rect(28f, 226f, 244f, 18f), "LỆNH CHIẾN ĐẤU", _modals.Kicker);
            bool previous = GUI.enabled;
            bool turn = state.Turn.Phase == TurnPhase.Player && !state.IsOver && player != null && !player.IsStaggered;
            bool move = turn && !player.HasMovedThisTurn && !player.IsRooted && state.Turn.CanSpend(player.Id, 1);
            bool act = turn && !player.HasActedThisTurn && state.Turn.CanSpend(player.Id, 1);
            float y = 252f;
            GUI.enabled = previous && move;
            if (_hud.Command(new Rect(28f, y, 244f, 28f), "Di chuyển", "[G]", _cmdMode == PlayerCommandMode.Move,
                player?.HasMovedThisTurn == true ? "Đã đi" : "")) SetCommandMode(PlayerCommandMode.Move);
            y += 30f;
            GUI.enabled = previous && act;
            if (_hud.Command(new Rect(28f, y, 244f, 28f), "Chém thường", "[S]", _cmdMode == PlayerCommandMode.Attack)) SetCommandMode(PlayerCommandMode.Attack);
            y += 30f;
            if (_hud.Command(new Rect(28f, y, 244f, 28f), "Trảm Tốc", "[1]", _cmdMode == PlayerCommandMode.Skill1)) SetCommandMode(PlayerCommandMode.Skill1);
            y += 30f;
            int burst = player?.GetCooldown("necrotic-burst") ?? 0;
            GUI.enabled = previous && act && burst == 0;
            if (_hud.Command(new Rect(28f, y, 244f, 28f), "Bùng Nổ Hoại Tử", "[2]", _cmdMode == PlayerCommandMode.Skill2, burst > 0 ? $"{burst}T" : "")) SetCommandMode(PlayerCommandMode.Skill2);
            y += 30f;
            int step = player?.GetCooldown("temporal-step") ?? 0;
            GUI.enabled = previous && act && step == 0;
            if (_hud.Command(new Rect(28f, y, 244f, 28f), "Bước Nhảy Thời Gian", "[E]", _cmdMode == PlayerCommandMode.Skill3, step > 0 ? $"{step}T" : "")) SetCommandMode(PlayerCommandMode.Skill3);
            y += 30f;
            GUI.enabled = previous && act;
            if (_hud.Command(new Rect(28f, y, 244f, 28f), "Hộ Kiếm", "[D]", false)) ExecuteGuard();
            y += 30f;
            GUI.enabled = previous && state.Snapshots.CanRewind;
            if (_hud.Command(new Rect(28f, y, 244f, 28f), "Tua ngược", "[R]", false)) ExecuteRewind();
            y += 30f;
            GUI.enabled = previous && state.Turn.Phase == TurnPhase.Player && !state.IsOver;
            if (_hud.Command(new Rect(28f, y, 244f, 28f), "Kết thúc lượt", "[Space]", true)) ExecuteEndTurn();
            GUI.enabled = previous;

            _hud.Panel(BattleHudView.InfoPanel);
            GUI.Label(new Rect(28f, 530f, 166f, 18f), "THÔNG TIN CHIẾN THUẬT", _modals.Kicker);
            if (_hud.Button(new Rect(204f, 526f, 68f, 25f), "Chi tiết")) OpenBattleInfo(1);
            var info = GetTacticalInformation();
            GUI.Label(new Rect(28f, 557f, 244f, 20f), info.Title, _hud.Bold);
            GUI.Label(new Rect(28f, 582f, 244f, 43f), info.Body, _hud.Body);
            _hud.Rule(new Rect(28f, 634f, 244f, 1f));
            GUI.Label(new Rect(28f, 644f, 244f, 17f), "BOSS ĐANG CHUẨN BỊ", _modals.Kicker);
            string next = "Quan sát vùng telegraph trên bàn cờ.";
            var boss = state.Units.Boss;
            if (!state.IsOver && boss != null && state.Telegraph.TryGet(boss.Id, out var intent) && _session.Skills.TryGet(intent.SkillId, out var skill))
                next = state.Knowledge.HasSeenBossSkill(skill.Id) ? skill.DisplayName : "??? · Chiêu chưa giải mã";
            GUI.Label(new Rect(28f, 665f, 244f, 21f), next, _hud.Bold);
            GUI.Label(new Rect(28f, 690f, 244f, 14f), $"Vòng lặp {state.Knowledge.Deaths}   ·   {state.Knowledge.KnownBossSkillCount} chiêu đã biết", _hud.Small);
        }

        private string GetSelectedCommandTip()
        {
            switch (_cmdMode)
            {
                case PlayerCommandMode.Move:
                    return "Di chuyển [G]: Đi tối đa 2 ô theo đường A* (Ô xanh lam). Né ô đỏ Telegraph!";
                case PlayerCommandMode.Attack:
                    return "Slash [S]: Đánh thường 4 DMG (tầm 1 ô quanh footprint Boss).";
                case PlayerCommandMode.Skill1:
                    return "Swift Slash [1]: Chém 5 DMG (Physical), tầm 1 ô, không hồi chiêu.";
                case PlayerCommandMode.Skill2:
                    return "Necrotic Burst [2]: Nổ 5 DMG hình chữ thập 5 ô (tầm 1–2, CD 1 lượt). Rê chuột xem vùng tím!";
                case PlayerCommandMode.Skill3:
                    return "Temporal Step [E]: Dịch chuyển 1–3 ô vượt Vực thẳm + nhận Guard (CD 2 lượt).";
                default:
                    return string.Empty;
            }
        }

        private void DrawCombatLogStrip()
        {
            Rect panel = BattleHudView.LogPanel;
            _hud.Panel(panel);
            GUI.Label(new Rect(panel.x + 16f, panel.y + 9f, 300f, 18f), "NHẬT KÝ CHIẾN ĐẤU", _modals.Kicker);
            if (_hud.Button(new Rect(panel.xMax - 148f, panel.y + 8f, 132f, 25f), "Xem nhật ký")) OpenBattleInfo(2);
            int start = Mathf.Max(0, _combatLog.Count - 2);
            float y = panel.y + 33f;
            if (_combatLog.Count == 0) GUI.Label(new Rect(panel.x + 16f, y, panel.width - 32f, 20f), "Hành trình đang chờ bước chân tiếp theo.", _hud.Small);
            for (int i = start; i < _combatLog.Count; i++, y += 18f)
                GUI.Label(new Rect(panel.x + 16f, y, panel.width - 32f, 18f), _combatLog[i], _hud.Small);
        }

        private void DrawBoardWorldLabels()
        {
            if (_mainCam == null) return;
            var state = _session.State;
            Rect board = BattleHudView.BoardRect;
            GUI.BeginGroup(board);
            for (int y = 0; y < state.Grid.Height; y++)
            {
                for (int x = 0; x < state.Grid.Width; x++)
                {
                    var cell = state.Grid.Get(new GridCoord(x, y));
                    Vector3 screen = _mainCam.WorldToScreenPoint(CoordToWorld(new GridCoord(x, y)));
                    if (screen.z < 0) continue;
                    Vector2 ui = BattleHudView.ScreenToUi(new Vector2(screen.x, Screen.height - screen.y), Screen.width, Screen.height) - board.position;
                    if (cell.TurnsUntilCollapse > 0) _hud.Tag(new Rect(ui.x - 18f, ui.y + 10f, 36f, 14f), $"{cell.TurnsUntilCollapse}T", BattleHudView.Gold);
                    else if (cell.Terrain == TerrainId.Chest) _hud.Tag(new Rect(ui.x - 20f, ui.y + 10f, 40f, 14f), "Rương", BattleHudView.Gold);
                    else if (cell.IsHazard) _hud.Tag(new Rect(ui.x - 17f, ui.y + 10f, 34f, 14f), $"−{cell.HazardDamagePerTurn} HP", BattleHudView.BossHealth);
                }
            }
            foreach (var unit in state.Units.All)
            {
                if (!_unitAnimators.TryGetValue(unit.Id, out var anim) || anim == null) continue;
                Vector3 top = anim.transform.position + new Vector3(0f, unit.SizeX > 1 ? 1.32f : 0.72f, 0f);
                Vector3 screen = _mainCam.WorldToScreenPoint(top);
                if (screen.z < 0) continue;
                Vector2 ui = BattleHudView.ScreenToUi(new Vector2(screen.x, Screen.height - screen.y), Screen.width, Screen.height) - board.position;
                _hud.Meter(new Rect(ui.x - 27f, ui.y - 7f, 54f, 7f), unit.Hp, unit.MaxHp,
                    unit.Faction == UnitFaction.Player ? BattleHudView.PlayerHealth : BattleHudView.BossHealth);
                GUI.Label(new Rect(ui.x - 30f, ui.y - 22f, 60f, 14f), $"{unit.Hp}/{unit.MaxHp}", _centerBoldStyle);
            }
            if (_vfxManager != null)
            {
                Color previous = GUI.contentColor;
                foreach (var popup in _vfxManager.ActivePopups)
                {
                    Vector3 screen = _mainCam.WorldToScreenPoint(popup.WorldPos);
                    if (screen.z < 0) continue;
                    Vector2 ui = BattleHudView.ScreenToUi(new Vector2(screen.x, Screen.height - screen.y), Screen.width, Screen.height) - board.position;
                    GUI.contentColor = popup.Color;
                    GUI.Label(new Rect(ui.x - 95f, ui.y - 14f, 190f, 26f), popup.Text, _popupStyle);
                }
                GUI.contentColor = previous;
            }
            GUI.EndGroup();
        }

        private void DrawDuelScreen()
        {
            var state = _session.State;
            var duel = state.Duel;
            var player = state.Units.Player;
            var boss = state.Units.Boss;
            if (duel == null || player == null || boss == null) return;

            Rect arena = new Rect(12f, 124f, UiW - 24f, UiH - 136f);
            var bgTex = ArtCatalog.GetBackground(duel.Definition.BackgroundId);
            GUI.DrawTexture(arena, bgTex, ScaleMode.StretchToFill);
            DrawRect(arena, new Color(0.03f, 0.03f, 0.06f, 0.22f));

            Rect bannerRect = new Rect(arena.x + 16, arena.y + 10, arena.width - 32, 82);
            GUI.Box(bannerRect, GUIContent.none, _panelStyle);

            string bossSkillName = duel.State.BossSkillId;
            if (_session.Skills.TryGet(duel.State.BossSkillId, out var bSkill))
            {
                bossSkillName = bSkill.DisplayName;
            }
            bool isBossSkillKnown = state.Knowledge.HasSeenBossSkill(duel.State.BossSkillId);
            string bossHeader = isBossSkillKnown
                ? $"Vòng {duel.State.Round} · {bossSkillName} · Uy lực {duel.State.BossPower} · {duel.State.BossElement.Value}"
                : $"Vòng {duel.State.Round} · Chiêu thức chưa giải mã (???)";
            string defaultSubtitle = isBossSkillKnown
                ? "Chiêu Boss đã được giải mã! Tự phán đoán khắc chế hoặc bấm [💡 Gợi ý] để xem cảnh báo Thắng/Hòa/Thua."
                : "Chiêu thức chưa từng gặp! Hãy tung 1 chiêu đối kháng để giải mã thông tin & lưu vào Chiêu đã học.";

            GUI.Label(new Rect(bannerRect.x + 14, bannerRect.y + 8, bannerRect.width - 380, 26),
                bossHeader, _headerStyle);
            GUI.Label(new Rect(bannerRect.x + 14, bannerRect.y + 38, bannerRect.width - 380, 38),
                string.IsNullOrEmpty(_lastDuelRoundNotice)
                    ? defaultSubtitle
                    : _lastDuelRoundNotice,
                _labelStyle);

            string hintBtnText = _showDuelHint ? "Gợi ý: Bật [H]" : "Gợi ý: Tắt [H]";
            if (GUI.Button(new Rect(bannerRect.xMax - 352, bannerRect.y + 18, 168, 38),
                hintBtnText, _showDuelHint ? _centerActiveBtnStyle : _centerBtnStyle))
            {
                ToggleDuelHint();
            }

            int knownCount = state.Knowledge?.KnownBossSkillCount ?? 0;
            if (GUI.Button(new Rect(bannerRect.xMax - 176, bannerRect.y + 18, 164, 38),
                $"Chiêu đã học ({knownCount})", _showLearnedSkillsModal ? _centerActiveBtnStyle : _centerBtnStyle))
            {
                ToggleLearnedSkillsModal();
            }

            int frameIdx = Mathf.FloorToInt(Time.unscaledTime * 6f) % 4;
            UnitAnimState pAnimState = (_duelVfxTimer > 0f && _duelVfxOnBoss) ? UnitAnimState.Attack : UnitAnimState.Idle;
            UnitAnimState bAnimState = (_duelVfxTimer > 0f && !_duelVfxOnBoss) ? UnitAnimState.Attack : UnitAnimState.Idle;

            var pFrames = ArtCatalog.GetUnitAnimFrames(player.Definition.Id, player.IsAlive ? pAnimState : UnitAnimState.Death);
            var bFrames = ArtCatalog.GetUnitAnimFrames(boss.Definition.Id, boss.IsAlive ? bAnimState : UnitAnimState.Death);

            Rect pRect = new Rect(arena.x + 95, arena.y + 110, 185, 185);
            float bossSize = boss.SizeX > 1 ? 235f : 210f;
            Rect bRect = new Rect(arena.xMax - 95 - bossSize, arena.y + 92, bossSize, bossSize);

            DrawSpriteOnGui(pRect, pFrames[frameIdx % pFrames.Length], flipX: false);
            DrawSpriteOnGui(bRect, bFrames[frameIdx % bFrames.Length], flipX: true);
            DrawDuelHealth(new Rect(pRect.x, pRect.yMax, pRect.width, 22), player);
            DrawDuelHealth(new Rect(bRect.x, bRect.yMax, bRect.width, 22), boss);
            DrawRunKnowledge(new Rect(pRect.x, pRect.yMax + 24, 290, 20), state.Knowledge);

            string pStatus = FormatUnitStatusTags(player);
            if (!string.IsNullOrEmpty(pStatus))
            {
                GUI.Box(new Rect(pRect.x, pRect.yMax + 44, pRect.width, 20), pStatus.Trim(' ', '·'), _badgeInfoStyle);
            }
            string bStatus = FormatUnitStatusTags(boss);
            if (!string.IsNullOrEmpty(bStatus))
            {
                GUI.Box(new Rect(bRect.x, bRect.yMax + 26, bRect.width, 20), bStatus.Trim(' ', '·'), _badgeDrawStyle);
            }

            if (_duelVfxTimer > 0f)
            {
                var vfxFrames = ArtCatalog.GetVfxFrames(_activeDuelVfxId);
                float normalized = 1f - (_duelVfxTimer / 0.70f);
                int hitLoop = _duelFinisherHitsShown > 1
                    ? Mathf.FloorToInt(normalized * _duelFinisherHitsShown * vfxFrames.Length) % vfxFrames.Length
                    : Mathf.Clamp(Mathf.FloorToInt(normalized * vfxFrames.Length), 0, vfxFrames.Length - 1);
                Rect vRect = _duelVfxOnBoss ? bRect : pRect;
                DrawSpriteOnGui(vRect, vfxFrames[hitLoop], flipX: false);

                if (_duelVfxOnBoss && _duelFinisherHitsShown > 1)
                {
                    int currentHit = Mathf.Clamp(Mathf.FloorToInt(normalized * _duelFinisherHitsShown) + 1, 1, _duelFinisherHitsShown);
                    string pips = new string('◆', currentHit) + new string('◇', _duelFinisherHitsShown - currentHit);
                    GUI.Box(new Rect(UiW * 0.5f - 150, arena.y + 115, 300, 30),
                        $"⚔ KẾT LIỄU LIÊN HOÀN: {pips} ({currentHit}/{_duelFinisherHitsShown})", _badgeWinStyle);
                }
            }

            if (_showDuelHint)
            {
                Rect hintStrip = new Rect(arena.x + 16, arena.yMax - 208f, arena.width - 32, 30f);
                GUI.Box(hintStrip, GUIContent.none, _subPanelStyle);
                string counterSummary;
                if (!isBossSkillKnown)
                {
                    counterSummary = "Chiêu Boss chưa được giải mã (???). Clash một vòng để ghi nhớ tên, hệ và uy lực.";
                }
                else
                {
                    var learnedCounters = state.Knowledge.GetWonClashPlayerSkills(duel.State.BossSkillId);
                    if (learnedCounters.Count > 0)
                    {
                        var displayNames = new List<string>();
                        for (int i = 0; i < learnedCounters.Count; i++)
                        {
                            displayNames.Add(_session.Skills.TryGet(learnedCounters[i], out var sk) ? sk.DisplayName : learnedCounters[i]);
                        }
                        counterSummary = $"Khắc chế đã học: {string.Join(", ", displayNames)}";
                    }
                    else
                    {
                        counterSummary = "Đã mở dự báo Thắng/Hòa/Thua. Thắng một vòng để lưu chiêu khắc chế vào sổ tay.";
                    }
                }
                GUI.Label(new Rect(hintStrip.x + 12, hintStrip.y + 4, hintStrip.width - 24, 22), counterSummary, _boldLabelStyle);
            }

            var options = duel.GetOptions();
            float cardW = (arena.width - 72f) / Mathf.Max(1, options.Count);
            float cardY = arena.yMax - 172f;

            for (int i = 0; i < options.Count; i++)
            {
                var opt = options[i];
                Rect card = new Rect(arena.x + 16 + i * (cardW + 20f), cardY, cardW, 158f);
                GUI.Box(card, GUIContent.none, _panelStyle);

                GUI.Label(new Rect(card.x + 12, card.y + 8, card.width - 24, 24),
                    $"[{i + 1}] {opt.DisplayName}", _headerStyle);

                int basePower = opt.Prediction.PlayerPower - opt.Prediction.Bonus;
                string skillElement = _session.Skills.TryGet(opt.SkillId, out var pSkill)
                    ? pSkill.Element.Value
                    : "Physical";

                if (!isBossSkillKnown)
                {
                    GUI.Label(new Rect(card.x + 12, card.y + 36, card.width - 24, 38),
                        $"Hệ: {skillElement}  |  Uy lực gốc: {basePower}\n(Chiêu Boss chưa giải mã: ??? — Clash 1 lần để mở thông tin)",
                        _labelStyle);

                    string unknownBadge = _showDuelHint
                        ? "❓ CHƯA GIẢI MÃ — CLASH 1 LẦN ĐỂ MỞ GỢI Ý"
                        : "❓ CHIÊU BOSS BÍ ẨN (???) — CLASH ĐỂ GIẢI MÃ";
                    GUI.Box(new Rect(card.x + 12, card.y + 80, card.width - 24, 28), unknownBadge, _badgeInfoStyle);
                }
                else if (_showDuelHint)
                {
                    string bonusSign = opt.Prediction.Bonus >= 0 ? $"+{opt.Prediction.Bonus}" : opt.Prediction.Bonus.ToString();
                    GUI.Label(new Rect(card.x + 12, card.y + 34, card.width - 24, 42),
                        $"Hệ: {skillElement}  |  Uy lực gốc: {basePower}  ({bonusSign} khắc chế)\n⇒ TỔNG UY LỰC: {opt.Prediction.PlayerPower}  (so với Boss {opt.Prediction.BossPower})",
                        _labelStyle);

                    GUIStyle badgeSt = opt.Prediction.Result == ClashResult.Win
                        ? _badgeWinStyle
                        : (opt.Prediction.Result == ClashResult.Draw ? _badgeDrawStyle : _badgeLoseStyle);
                    bool learnedWin = state.Knowledge.HasWonClash(duel.State.BossSkillId, opt.SkillId);
                    string winLabel = learnedWin ? "★ ĐÃ HỌC KHẮC CHẾ" : "DỰ BÁO: THẮNG";
                    string badgeText = opt.Prediction.Result == ClashResult.Win
                        ? $"{winLabel} (+{duel.Definition.FinisherCount} ĐÒN KẾT LIỄU)"
                        : (opt.Prediction.Result == ClashResult.Draw
                            ? "DỰ BÁO: HÒA (MỖI BÊN -10%)"
                            : "DỰ BÁO: THUA (ĂN ĐÒN BOSS)");
                    GUI.Box(new Rect(card.x + 12, card.y + 80, card.width - 24, 28), badgeText, badgeSt);
                }
                else
                {
                    GUI.Label(new Rect(card.x + 12, card.y + 36, card.width - 24, 38),
                        $"Hệ: {skillElement}  |  Uy lực gốc: {basePower}\n(Chiêu Boss đã học: Uy lực {duel.State.BossPower} | Hệ {duel.State.BossElement.Value})",
                        _labelStyle);

                    if (state.Knowledge.HasWonClash(duel.State.BossSkillId, opt.SkillId))
                    {
                        GUI.Box(new Rect(card.x + 12, card.y + 80, card.width - 24, 28),
                            "★ KÝ ỨC ĐÃ HỌC: ĐÃ TỪNG KHẮC CHẾ THÀNH CÔNG", _badgeWinStyle);
                    }
                    else
                    {
                        GUI.Box(new Rect(card.x + 12, card.y + 80, card.width - 24, 28),
                            "🔒 ẨN DỰ BÁO — Bấm [💡 GỢI Ý] để xem Thắng/Thua", _badgeInfoStyle);
                    }
                }

                if (GUI.Button(new Rect(card.x + 12, card.y + 114, card.width - 24, 32),
                    $"Tung chiêu [{i + 1}]", _centerActiveBtnStyle))
                {
                    _session.TryExecute(ActionRequest.ClashSkill(player.Id, opt.SkillId));
                }
            }
        }

        private void DrawPauseModal()
        {
            Rect modal = new Rect(340f, 48f, 600f, 624f);
            string stageName = _session?.State?.Stage?.DisplayName ?? _currentStageId;
            int knownSkills = _session?.Knowledge?.KnownBossSkillCount ?? 0;
            if (_modals.BeginWindow(modal, "KHOẢNH KHẮC TĨNH LẶNG", "Tạm dừng hành trình", stageName))
            {
                TogglePause();
                return;
            }
            Rect body = _modals.Content(modal);
            float bx = body.x;
            float bw = body.width;
            float y = body.y;
            if (_modals.Button(new Rect(bx, y, bw, 40f), "Tiếp tục chơi [ESC]", true)) { TogglePause(); return; }
            y += 48f;
            if (_modals.Button(new Rect(bx, y, bw, 36f), $"Chiêu đã học ({knownSkills}) [K]")) ToggleLearnedSkillsModal();
            y += 44f;
            if (_modals.Button(new Rect(bx, y, bw, 36f), "Hướng dẫn & phím tắt")) ToggleTutorialModal();
            y += 44f;
            bool canRewind = _screenState == AppScreenState.Playing && _session?.State?.Snapshots?.CanRewind == true;
            bool prevEnabled = GUI.enabled;
            GUI.enabled = prevEnabled && canRewind;
            if (_modals.Button(new Rect(bx, y, bw, 36f), "Tua ngược checkpoint [R]"))
            {
                SetPaused(false);
                ExecuteRewind();
                GUI.enabled = prevEnabled;
                return;
            }
            GUI.enabled = prevEnabled;
            y += 44f;
            if (_modals.Button(new Rect(bx, y, bw, 36f), "Chơi lại ải này · Giữ ký ức"))
            {
                LoadStage(_currentStageId, playIntro: false);
                return;
            }
            y += 44f;
            if (_modals.Button(new Rect(bx, y, bw, 36f), "Chơi lại từ đầu · Xóa ký ức"))
            {
                ResetRun();
                return;
            }
            y += 44f;
            if (_modals.Button(new Rect(bx, y, bw, 36f), "Cài đặt"))
            {
                CloseAllModals();
                _showSettingsModal = true;
                PlaySfx("ui_select");
            }
            y += 44f;
            if (_modals.Button(new Rect(bx, y, bw, 36f), "Về sảnh chờ")) EnterMainMenu();
            _modals.Footer(modal, $"{_session?.Knowledge?.Deaths ?? 0} vòng lặp  ·  {knownSkills} chiêu Boss đã biết");
        }

        private void DrawLearnedSkillsModal()
        {
            var knowledge = _session?.Knowledge;
            var seen = knowledge != null ? knowledge.GetSeenBossSkillIds() : Array.Empty<string>();
            Rect modal = new Rect(190f, 48f, 900f, 624f);
            if (_modals.BeginWindow(modal, "SỔ TAY KÝ ỨC VÒNG LẶP", "Chiêu thức đã học",
                $"{seen.Count} chiêu Boss đã giải mã   ·   {knowledge?.Deaths ?? 0} vòng lặp   ·   Ký ức theo bạn qua các ải."))
            {
                CloseUtilityModal();
                return;
            }
            var bossCards = new List<(string Title, string Body)>();
            if (seen.Count == 0)
                bossCards.Add(("Chưa có ký ức về tuyệt kỹ",
                    "Giao chiến trên bàn cờ hoặc Clash trong Duel để giải mã chiêu Boss. Thông tin chiêu và các đòn khắc chế từng thắng sẽ được ghi lại tại đây."));
            for (int i = 0; i < seen.Count; i++)
            {
                string id = seen[i];
                _session.Skills.TryGet(id, out var skill);
                var counters = knowledge.GetWonClashPlayerSkills(id);
                var counterNames = new List<string>();
                for (int j = 0; j < counters.Count; j++)
                    counterNames.Add(_session.Skills.TryGet(counters[j], out var counter) ? counter.DisplayName : counters[j]);
                string stats = skill == null ? "Thông tin chiêu đang được ghi nhận." :
                    $"Hệ {skill.Element.Value}   ·   Uy lực Duel {skill.Power}   ·   Sát thương bàn cờ {skill.BoardPower}";
                string learned = counterNames.Count > 0 ? "Khắc chế đã thắng Clash: " + string.Join(", ", counterNames)
                    : "Chưa ghi nhận đòn khắc chế. Thắng một vòng Duel để lưu lại lời giải.";
                bossCards.Add((skill?.DisplayName ?? id, stats + "\n\n" + learned));
            }
            var hidden = new HashSet<string>(StringComparer.Ordinal);
            var duelSkills = _session?.State?.Stage?.Duel?.BossSkillIds;
            var boardSkills = _session?.State?.Units?.Boss?.Definition?.SkillIds;
            if (duelSkills != null) foreach (string id in duelSkills)
                if (!string.IsNullOrEmpty(id) && (knowledge == null || !knowledge.HasSeenBossSkill(id))) hidden.Add(id);
            if (boardSkills != null) foreach (string id in boardSkills)
                if (!string.IsNullOrEmpty(id) && (knowledge == null || !knowledge.HasSeenBossSkill(id))) hidden.Add(id);
            foreach (string ignored in hidden)
                bossCards.Add(("??? · Chưa giải mã", "Hệ: ???   ·   Uy lực: ???   ·   Khắc chế: chưa rõ\nGiao chiến hoặc Clash với Boss ải này để mở khóa thông tin."));

            var playerCards = new List<(string Title, string Body)>();
            foreach (string id in UnitCatalog.CreateWanderer().SkillIds)
            {
                if (_session == null || !_session.Skills.TryGet(id, out var skill)) continue;
                string clash = skill.IsClashSkill ? $"Uy lực Clash {skill.Power}" : "Chỉ bàn cờ";
                playerCards.Add((skill.DisplayName,
                    $"Hệ {skill.Element.Value}   ·   {clash}\nTầm {skill.RangeMin}–{skill.RangeMax} ô   ·   Sát thương bàn cờ {skill.BoardPower}   ·   Hồi chiêu {skill.CooldownTurns} lượt"));
            }
            Rect view = _modals.Content(modal);
            float width = view.width - 20f;
            float height = 88f;
            foreach (var entry in bossCards) height += _modals.TextCardHeight(width, entry.Title, entry.Body) + 12f;
            foreach (var entry in playerCards) height += _modals.TextCardHeight(width, entry.Title, entry.Body) + 12f;
            _codexScroll = _modals.BeginScroll(view, _codexScroll, new Rect(0, 0, width, height));
            float y = 0f;
            GUI.Label(new Rect(4f, y, width - 8f, 30f), "01 · TUYỆT KỸ BOSS & KHẮC CHẾ", _modals.Kicker);
            y += 36f;
            foreach (var entry in bossCards)
            {
                float cardHeight = _modals.TextCardHeight(width, entry.Title, entry.Body);
                _modals.TextCard(new Rect(0, y, width, cardHeight), entry.Title, entry.Body);
                y += cardHeight + 12f;
            }
            GUI.Label(new Rect(4f, y + 6f, width - 8f, 30f), "02 · KỸ NĂNG CỦA KẺ LANG THANG", _modals.Kicker);
            y += 42f;
            foreach (var entry in playerCards)
            {
                float cardHeight = _modals.TextCardHeight(width, entry.Title, entry.Body);
                _modals.TextCard(new Rect(0, y, width, cardHeight), entry.Title, entry.Body);
                y += cardHeight + 12f;
            }
            _modals.EndScroll();
            _modals.Footer(modal, "Chiêu chưa gặp vẫn được che bằng ???.");
            if (_modals.CloseButton(modal, "Đóng [ESC / K]")) CloseUtilityModal();
        }

        private void DrawRunKnowledge(Rect rect, IRunKnowledge knowledge)
        {
            if (knowledge == null) return;
            GUI.Label(rect, $"Vòng lặp: {knowledge.Deaths}  |  Chiêu đã biết: {knowledge.KnownBossSkillCount}", _labelStyle);
        }

        private void DrawDuelHealth(Rect rect, UnitState unit)
        {
            _hud.Meter(rect, unit.Hp, unit.MaxHp, unit.Faction == UnitFaction.Player ? BattleHudView.PlayerHealth : BattleHudView.BossHealth);
            GUI.Label(rect, $"HP {unit.Hp} / {unit.MaxHp}", _centerBoldStyle);
        }

        private static void DrawSpriteOnGui(Rect dst, Sprite sp, bool flipX)
        {
            if (sp == null || sp.texture == null) return;
            Texture2D tex = sp.texture;
            Rect tr = sp.textureRect;
            Rect uv = new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height);
            if (flipX)
            {
                uv = new Rect(uv.x + uv.width, uv.y, -uv.width, uv.height);
            }
            GUI.DrawTextureWithTexCoords(dst, tex, uv);
        }

        private void DrawPhase2TransitionOverlay()
        {
            float progress = Mathf.Clamp01(1f - _transitionTimer / TransitionDuration);
            float alpha = Mathf.Sin(progress * Mathf.PI);
            var topLeft = BattleHudView.ScreenToUi(Vector2.zero, Screen.width, Screen.height);
            var bottomRight = BattleHudView.ScreenToUi(new Vector2(Screen.width, Screen.height), Screen.width, Screen.height);
            DrawRect(new Rect(topLeft.x, topLeft.y, bottomRight.x - topLeft.x, bottomRight.y - topLeft.y), new Color(0.02f, 0.035f, 0.035f, alpha * 0.94f));
            Color previous = GUI.color;
            GUI.color *= new Color(1f, 1f, 1f, alpha);
            _hud.Panel(new Rect(340f, 260f, 600f, 180f));
            GUI.Label(new Rect(364f, 280f, 552f, 24f), "PHASE 2 · DUEL", _centerBoldStyle);
            GUI.Label(new Rect(364f, 312f, 552f, 48f), "Đối đầu trực diện", _phase2BannerStyle);
            GUI.Label(new Rect(364f, 369f, 552f, 24f), "Boss dưới 70% HP · Chuẩn bị chọn chiêu khắc chế", _centerBoldStyle);
            _hud.Meter(new Rect(364f, 416f, 552f, 5f), Mathf.RoundToInt(progress * 100f), 100, BattleHudView.Gold);
            GUI.color = previous;
        }

        private void DrawStageResultModal()
        {
            var state = _session.State;
            var result = state.Result;
            bool ending = result == StageResult.EndingA || result == StageResult.EndingB;
            string title, description, kicker;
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
                kicker = "VÒNG LẶP LẠI BẮT ĐẦU"; title = result == StageResult.DefeatTurnLimit ? "Thời gian đã cạn" : "Hành trình chưa khép lại";
                description = "Thử thách này đã kết thúc, nhưng ký ức về tuyệt kỹ Boss và các đòn khắc chế vẫn còn. Hãy tua ngược thời gian hoặc chơi lại để thử một hướng đi khác.";
            }
            Rect modal = new Rect(270f, 150f, 740f, 420f);
            _modals.BeginWindow(modal, kicker, title, state.Stage.DisplayName, closable: false);
            Rect content = _modals.Content(modal);
            _modals.TextCard(new Rect(content.x, content.y, content.width, 140f), "Dấu chân còn lại", description);
            GUI.Label(new Rect(content.x + 8f, content.y + 159f, content.width - 16f, 24f),
                $"{state.Knowledge.Deaths} vòng lặp   ·   {state.Knowledge.KnownBossSkillCount} chiêu Boss đã học", _modals.Muted);
            _modals.Footer(modal, "");
            float y = modal.yMax - 49f;
            if (ending)
            {
                if (_modals.Button(new Rect(modal.x + 32f, y, 320f, 36f), "Về sảnh chờ", true)) { EnterMainMenu(); return; }
                if (_modals.Button(new Rect(modal.x + 368f, y, 340f, 36f), "Bắt đầu hành trình mới")) ResetRun();
            }
            else
            {
                bool previous = GUI.enabled;
                GUI.enabled = previous && state.Snapshots.CanRewind;
                if (_modals.Button(new Rect(modal.x + 32f, y, 190f, 36f), "Tua ngược")) { ExecuteRewind(); GUI.enabled = previous; return; }
                GUI.enabled = previous;
                if (_modals.Button(new Rect(modal.x + 238f, y, 244f, 36f), result == StageResult.Victory ? "Tiếp tục hành trình" : "Chơi lại ải này", true))
                { LoadStage(result == StageResult.Victory ? GetNextStageId(_currentStageId) : _currentStageId, playIntro: result == StageResult.Victory); return; }
                if (_modals.Button(new Rect(modal.x + 498f, y, 210f, 36f), "Về sảnh chờ")) EnterMainMenu();
            }
        }

        private static string GetNextStageId(string current)
        {
            switch (current)
            {
                case "stage-1": return "stage-2";
                case "stage-2": return "stage-3";
                case "stage-3": return "stage-4";
                case "stage-4": return "stage-5";
                default: return "stage-1";
            }
        }

        private void DrawSettingsModal()
        {
            Rect modal = new Rect(170f, 48f, 940f, 624f);
            if (_modals.BeginWindow(modal, "TÙY CHỈNH HÀNH TRÌNH", "Cài đặt",
                "Điều chỉnh âm thanh, nhịp hoạt ảnh và cách hiển thị bàn cờ."))
            {
                SaveSettingsAndClose();
                return;
            }
            Rect body = _modals.Content(modal);
            float column = (body.width - 20f) * 0.5f;
            Rect audio = new Rect(body.x, body.y, column, body.height);
            Rect display = new Rect(body.x + column + 20f, body.y, column, body.height);
            _modals.Card(audio);
            _modals.Card(display);
            GUI.Label(new Rect(audio.x + 20f, audio.y + 16f, audio.width - 40f, 28f), "Âm thanh & nhịp chơi", _modals.Heading);
            _options.MasterVolume = _modals.Slider(new Rect(audio.x + 20f, audio.y + 56f, audio.width - 40f, 60f), "Âm lượng tổng", _options.MasterVolume);
            _options.BgmVolume = _modals.Slider(new Rect(audio.x + 20f, audio.y + 124f, audio.width - 40f, 60f), "Nhạc nền", _options.BgmVolume);
            _options.SfxVolume = _modals.Slider(new Rect(audio.x + 20f, audio.y + 192f, audio.width - 40f, 60f), "Hiệu ứng", _options.SfxVolume);
            GUI.Label(new Rect(audio.x + 20f, audio.y + 269f, audio.width - 40f, 24f), "Tốc độ hoạt ảnh", _modals.Body);
            float[] speeds = { 1f, 1.5f, 2f };
            float speedWidth = (audio.width - 56f) / speeds.Length;
            for (int i = 0; i < speeds.Length; i++)
                if (_modals.Button(new Rect(audio.x + 20f + i * (speedWidth + 8f), audio.y + 307f, speedWidth, 34f),
                    $"×{speeds[i]:0.#}", Mathf.Approximately(_options.AnimationSpeed, speeds[i]))) _options.AnimationSpeed = speeds[i];
            GUI.Label(new Rect(audio.x + 20f, audio.y + 365f, audio.width - 40f, 30f), "Âm lượng được nghe thử ngay khi điều chỉnh.", _modals.Small);

            GUI.Label(new Rect(display.x + 20f, display.y + 16f, display.width - 40f, 28f), "Hiển thị", _modals.Heading);
            GUI.Label(new Rect(display.x + 20f, display.y + 56f, display.width - 40f, 24f), "Độ phân giải", _modals.Body);
            int count = GameOptionsModel.SupportedResolutions.Length;
            float resWidth = (display.width - 40f - (count - 1) * 8f) / count;
            for (int i = 0; i < count; i++)
            {
                var (width, height) = GameOptionsModel.SupportedResolutions[i];
                if (_modals.Button(new Rect(display.x + 20f + i * (resWidth + 8f), display.y + 92f, resWidth, 34f),
                    $"{width}×{height}", _options.ResolutionIndex == i)) _options.ResolutionIndex = i;
            }
            float toggleY = display.y + 154f;
            float toggleWidth = display.width - 40f;
            _options.Fullscreen = _modals.Toggle(new Rect(display.x + 20f, toggleY, toggleWidth, 36f), "Toàn màn hình", _options.Fullscreen);
            _options.ShowGridOverlay = _modals.Toggle(new Rect(display.x + 20f, toggleY + 42f, toggleWidth, 36f), "Hiển thị lưới ô cờ", _options.ShowGridOverlay);
            _options.ShowDangerZoneWarning = _modals.Toggle(new Rect(display.x + 20f, toggleY + 84f, toggleWidth, 36f), "Cảnh báo vùng nguy hiểm", _options.ShowDangerZoneWarning);
            _options.ShowDevStageBar = _modals.Toggle(new Rect(display.x + 20f, toggleY + 126f, toggleWidth, 36f), "Thanh chuyển ải nhanh", _options.ShowDevStageBar);
            GUI.Label(new Rect(display.x + 20f, display.y + 365f, display.width - 40f, 36f),
                "Độ phân giải và toàn màn hình có hiệu lực khi chạy bản game.", _modals.Small);
            ApplyAudioOptions();
            _modals.Footer(modal, "Lưu lựa chọn cho những lần chơi tiếp theo.");
            if (_modals.Button(new Rect(modal.xMax - 210f, modal.yMax - 49f, 178f, 36f), "Lưu và áp dụng", true)) SaveSettingsAndClose();
        }

        private void SaveSettingsAndClose()
        {
            _options.SaveToPrefs();
            _options.ApplyDisplaySettings();
            _showSettingsModal = false;
            PlaySfx("ui_confirm");
        }

        private static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
            _mainMenu.Release();
            _cutscene.Dispose();
            _hud?.Release();
            _modals.Release();
            UnsubscribeAll();
        }
    }
}
