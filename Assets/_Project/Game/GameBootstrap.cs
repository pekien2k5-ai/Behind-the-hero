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
using UnityEngine.EventSystems;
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
        private GridCoord _inspectedCoord = GridCoord.None;
        private bool _showDuelHint;
        private int _selectedMenuStageIndex;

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
        private Rect _boardViewportRect;
        private bool _hasCustomBoardViewport;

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
        public GameOptionsModel Options => _options;
        public PlayerCommandMode CommandMode => _cmdMode;
        public GridCoord InspectedCoord => _inspectedCoord;
        public string CombatBannerText => _combatBannerText;
        public float EnemyBeatTimer => _enemyBeatTimer;
        public float TransitionTimer => _transitionTimer;
        public float TransitionProgress => Mathf.Clamp01(1f - _transitionTimer / TransitionDuration);
        public bool IsTransitioning => _transitionTimer > 0f;
        public string LastDuelRoundNotice => _lastDuelRoundNotice;
        public float DuelVfxTimer => _duelVfxTimer;
        public string ActiveDuelVfxId => _activeDuelVfxId;
        public bool DuelVfxOnBoss => _duelVfxOnBoss;
        public int DuelFinisherHitsShown => _duelFinisherHitsShown;
        public bool ShowBattleInfoModal => _showBattleInfo;
        public int BattleInfoTab => _battleInfoTab;
        public int SelectedMenuStageIndex => _selectedMenuStageIndex;
        public Camera MainCamera => _mainCam;
        public VfxPopupManager VfxManager => _vfxManager;
        public bool HasAnyMenuModal => _showStageSelectModal || _showLearnedSkillsModal || _showSettingsModal ||
            _showLoreModal || _showTutorialModal || _showCreditsModal;
        public bool HasOverlayModal => _isPaused || _showSettingsModal || _showLearnedSkillsModal ||
            _showLoreModal || _showTutorialModal || _showCreditsModal || _showBattleInfo;
        public bool IsEndingBackdropActive => _screenState == AppScreenState.Playing &&
            !HasActiveDialogue && _session?.State != null &&
            (_session.State.Result == StageResult.EndingA || _session.State.Result == StageResult.EndingB) &&
            _cutscene.Scene != null;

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

        public void ApplyAudioOptions()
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
            _isPaused = false;
            _lastNewlyRevealedBossSkillId = null;
            CloseAllModals();
            var result = _session?.State?.Result ?? StageResult.None;
            if (result == StageResult.EndingA || result == StageResult.EndingB)
            {
                _hasActiveRun = false;
                _cutscene.Reset();
            }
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

        public void OpenStageSelectModal()
        {
            CloseAllModals();
            _selectedMenuStageIndex = Mathf.Max(0, Array.IndexOf(StageIds, _currentStageId));
            _showStageSelectModal = true;
            PlaySfx("ui_select");
        }

        public void SetSelectedMenuStageIndex(int index)
        {
            _selectedMenuStageIndex = Mathf.Max(0, index);
            PlaySfx("ui_select");
        }

        public void OpenSettingsModal()
        {
            CloseAllModals();
            _showSettingsModal = true;
            PlaySfx("ui_select");
        }

        public void RequestQuitGame() => QuitGame();

        public void SetBattleInfoTab(int tab)
        {
            _battleInfoTab = Mathf.Clamp(tab, 0, 2);
            PlaySfx("ui_select");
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
            PlaySfx("ui_select");
        }

        public void ToggleLoreModal()
        {
            bool next = !_showLoreModal;
            CloseAllModals();
            _showLoreModal = next;
            PlaySfx("ui_select");
        }

        public void ToggleTutorialModal()
        {
            bool next = !_showTutorialModal;
            CloseAllModals();
            _showTutorialModal = next;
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
            var choices = _dialogueRunner.Current.Choices;
            int visibleIdx = 0;
            bool validAvailableChoice = false;
            for (int i = 0; i < choices.Count; i++)
            {
                var choice = choices[i];
                bool avail = choice.IsAvailable(_session.Knowledge);
                if (!avail && choice.HideWhenFalse) continue;
                if (visibleIdx == choiceIndex)
                {
                    validAvailableChoice = avail;
                    break;
                }
                visibleIdx++;
            }
            if (!validAvailableChoice) return;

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
                PushCombatLog($"► Mở rương tại ({e.Coord.X},{e.Coord.Y}): hồi +{e.HpRestored} HP.");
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
                PushCombatLog($"  → {tName} nhận -{e.Amount} HP{tag}.");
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
                    PushCombatLog("► Boss xuống dưới 70% HP → Chuyển Phase 2: Duel Mode!");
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
                        PushCombatLog($"[Sổ tay] Giải mã chiêu Boss: {revealed.DisplayName} (Hệ {revealed.Element.Value} · Uy lực {revealed.Power})!");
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
                    ? $"[MỚI] GIẢI MÃ CHIÊU: [{bName}] (Hệ {bElem} · Uy lực {e.BossPower}) — {outcomeVi}"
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
                PushCombatLog($"[Tua ngược] Rewind về {checkpoint} (Ký ức chiêu được bảo toàn).");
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
            _mainCam.rect = ResolveBoardViewportRect();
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

            HandleGlobalEscapeShortcut();

            if (_screenState == AppScreenState.MainMenu)
            {
                SetBoardVisibility(false);
                return;
            }

            if (_session?.State == null) return;

            if (_mainCam != null)
            {
                bool showBoardViewport = _screenState == AppScreenState.Playing && !_session.State.Duel.IsActive;
                _mainCam.rect = showBoardViewport ? ResolveBoardViewportRect() : new Rect(0f, 0f, 1f, 1f);
            }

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

            if (_screenState != AppScreenState.MainMenu && !(_session?.State?.IsOver == true))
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

        public void SetBoardViewportNormalizedRect(Rect normalizedRect)
        {
            float x = Mathf.Clamp01(normalizedRect.x);
            float y = Mathf.Clamp01(normalizedRect.y);
            float w = Mathf.Clamp(normalizedRect.width, 0.05f, 1f - x);
            float h = Mathf.Clamp(normalizedRect.height, 0.05f, 1f - y);
            _boardViewportRect = new Rect(x, y, w, h);
            _hasCustomBoardViewport = true;
        }

        private Rect ResolveBoardViewportRect()
        {
            if (_hasCustomBoardViewport) return _boardViewportRect;
            float width = Mathf.Max(1f, Screen.width);
            float height = Mathf.Max(1f, Screen.height);
            float scale = Mathf.Min(width / UiW, height / UiH);
            float originX = (width - UiW * scale) * 0.5f;
            float originY = (height - UiH * scale) * 0.5f;
            const float boardX = 300f, boardY = 124f, boardW = 968f, boardH = 492f;
            return new Rect(
                (originX + boardX * scale) / width,
                (height - originY - (boardY + boardH) * scale) / height,
                boardW * scale / width,
                boardH * scale / height);
        }

        public bool TryGetUnitWorldPosition(UnitId id, out Vector3 worldPos)
        {
            if (_unitAnimators.TryGetValue(id, out var anim) && anim != null)
            {
                worldPos = anim.transform.position;
                return true;
            }
            worldPos = Vector3.zero;
            return false;
        }

        public static Vector3 GridCoordToWorld(GridCoord c) => CoordToWorld(c);

        public void SetCommandMode(PlayerCommandMode mode)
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

            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                _hoverCoord = GridCoord.None;
                _previewPathCells.Clear();
                _aoePreviewCells.Clear();
                return;
            }

            Vector2 mpos = mouse.position.ReadValue();
            Vector2 norm = new Vector2(mpos.x / Mathf.Max(1f, Screen.width), mpos.y / Mathf.Max(1f, Screen.height));
            if (!_mainCam.rect.Contains(norm))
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

        public void ExecuteGuard()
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

        public void ExecuteRewind()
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

        public void ExecuteEndTurn()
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

        public void ExecuteDuelSkill(string skillId)
        {
            var duel = _session?.State?.Duel;
            var player = _session?.State?.Units?.Player;
            if (duel == null || !duel.IsActive || player == null || string.IsNullOrEmpty(skillId)) return;
            _session.TryExecute(ActionRequest.ClashSkill(player.Id, skillId));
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

        public void CloseUtilityModal()
        {
            CloseAllModals();
            PlaySfx("ui_select");
        }

        public void OpenBattleInfo(int tab = 0)
        {
            CloseAllModals();
            _showBattleInfo = true;
            _battleInfoTab = Mathf.Clamp(tab, 0, 2);
            PlaySfx("ui_select");
        }

        public (string Title, string Body) GetTacticalInformation()
        {
            var state = _session.State;
            if (_inspectedCoord.IsValid && state.Grid.InBounds(_inspectedCoord))
            {
                var cell = state.Grid.Get(_inspectedCoord);
                var terrain = TerrainCatalog.Get(cell.Terrain);
                string extra = cell.TurnsUntilCollapse > 0 ? $"\nSàn sẽ sập sau {cell.TurnsUntilCollapse} lượt." : "";
                if (cell.IsHazard) extra += $"\nSát thương địa hình: {cell.HazardDamagePerTurn} HP cuối lượt.";
                return ($"Ô ({_inspectedCoord.X}, {_inspectedCoord.Y}) · {terrain.DisplayName}", terrain.TacticalDescription + extra);
            }
            return ("Lệnh đang chọn", GetSelectedCommandTip());
        }

        public static string FormatStatusSummary(UnitState unit)
        {
            if (unit == null || unit.Statuses.Count == 0) return "Không có hiệu ứng";
            var names = new List<string>();
            foreach (var status in unit.Statuses.Effects)
                names.Add($"{status.Id.Value} ({unit.Statuses.GetRemaining(status.Id)}T)");
            return string.Join(", ", names);
        }

        public static string FormatUnitStatusTags(UnitState unit)
        {
            if (unit == null || unit.Statuses.Count == 0) return string.Empty;
            var list = new List<string>();
            foreach (var st in unit.Statuses.Effects)
            {
                list.Add($"{st.Id.Value.ToUpperInvariant()}({unit.Statuses.GetRemaining(st.Id)}T)");
            }
            return " · " + string.Join(", ", list);
        }

        public string GetSelectedCommandTip()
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

        public static string GetNextStageId(string current)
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

        public void PlayUiSelectSfx() => PlaySfx("ui_select");

        public void SaveSettingsAndClose()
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
            _cutscene.Release();
            UnsubscribeAll();
        }
    }
}
