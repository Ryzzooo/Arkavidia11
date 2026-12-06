using System;
using System.Collections.Generic;
using UnityEngine;
using YokaiBlast.Audio;
using YokaiBlast.Combat;
using YokaiBlast.Core;
using YokaiBlast.GridPuzzle;
using YokaiBlast.Progression;
using YokaiBlast.UI;

namespace YokaiBlast.GameFlow
{
    public sealed class GameFlowController : MonoBehaviour
    {
        [Header("Configuration")]
        [SerializeField] private GameConfigRegistrySO configRegistry;
        [SerializeField] private float enemySpawnX = 10f;

        [Header("Scene Views & Services")]
        [SerializeField] private AudioManager audioManager;
        [SerializeField] private LoadingScreenView loadingView;
        [SerializeField] private MainMenuView mainMenuView;
        [SerializeField] private GameObject gameplayRoot;
        [SerializeField] private CombatHudView combatHudView;
        [SerializeField] private PuzzleGridView puzzleGridView;
        [SerializeField] private BlockQueueView blockQueueView;
        [SerializeField] private TutorialOverlayView tutorialOverlayView;
        [SerializeField] private Transform shakeTarget;
        [SerializeField] private float deadlockDefeatDelay = 1f;

        [Header("Line Clear Combo Audio")]
        [SerializeField] private float comboWindow = 5.0f;
        [SerializeField] private int maxCombo = 5;

        private enum TutorialPhase
        {
            None,
            WaitingForEnemy,
            WaitingForPlacement
        }

        private const int TutorialBlockSlotIndex = 1;
        private const float TutorialEnemyVisibleOffset = 1.2f;
        private readonly float[] pentatonicSemitones = { 0f, 2f, 4f, 7f, 9f };
        private int currentAudioCombo = 0;
        private float lastLineClearTime = -999f;

        private ProgressionService progression;
        private GameState currentState = GameState.Loading;
        private StageId activeStageId = StageId.Chapter1;
        private bool isPaused;
        private TutorialPhase tutorialPhase = TutorialPhase.None;
        private Vector2Int tutorialTargetCell;
        private PolyominoShape tutorialBlockShape;

        private PuzzleGrid puzzleGrid;
        private BlockQueueController queueController;
        private CombatSession combatSession;
        private GameplayRunBinding runBinding;
        private Coroutine deadlockRoutine;


        public GameState CurrentState => currentState;
        public ProgressionService Progression => progression;
        public CombatSession ActiveCombatSession => combatSession;
        public PuzzleGrid ActivePuzzleGrid => puzzleGrid;
        public BlockQueueController ActiveQueueController => queueController;

        public void ConfigureSceneReferences(
            GameConfigRegistrySO registry,
            AudioManager audio,
            LoadingScreenView loading,
            MainMenuView mainMenu,
            GameObject gameplayContainer,
            CombatHudView hudView,
            PuzzleGridView gridView,
            BlockQueueView queueView,
            Transform cameraShakeTarget)
        {
            configRegistry = registry;
            audioManager = audio;
            loadingView = loading;
            mainMenuView = mainMenu;
            gameplayRoot = gameplayContainer;
            combatHudView = hudView;
            puzzleGridView = gridView;
            blockQueueView = queueView;
            shakeTarget = cameraShakeTarget;
        }

        private void Awake()
        {
            ProgressionSettings progSettings = configRegistry != null && configRegistry.ProgressionConfig != null
                ? configRegistry.ProgressionConfig.ToSettings()
                : ProgressionSettings.Default;

            progression = new ProgressionService(progSettings);

            PlayerPrefs.DeleteKey("YokaiBlast.Audio.BgmVolume");
            PlayerPrefs.DeleteKey("YokaiBlast.Audio.SfxVolume");
            PlayerPrefs.DeleteKey("YokaiBlast.Audio.Muted");

            if (audioManager != null && configRegistry != null && configRegistry.AudioLibrary != null)
            {
                audioManager.SetLibrary(configRegistry.AudioLibrary);
            }

            if (shakeTarget == null && Camera.main != null)
            {
                shakeTarget = Camera.main.transform;
            }
        }

        private void Start()
        {
            WirePersistentViews();
            EnterLoadingState();
        }

        private void Update()
        {
            if (currentState != GameState.Playing || isPaused || combatSession == null) return;

            // Freeze combat completely while the player has not placed the required tutorial block.
            if (tutorialPhase == TutorialPhase.WaitingForPlacement) return;

            combatSession.Tick(Time.deltaTime);

            if (tutorialPhase == TutorialPhase.WaitingForEnemy && HasVisibleEnemyForTutorial())
            {
                BeginTutorialPlacementPrompt();
            }
        }

        private void OnDisable()
        {
            Time.timeScale = 1f;
        }

        private void OnDestroy()
        {
            CleanupActiveRun();
            Time.timeScale = 1f;
        }

        public void EnterLoadingState()
        {
            CleanupActiveRun();
            SetState(GameState.Loading);
            audioManager?.PlayMenuBgm();
            if (loadingView != null)
            {
                loadingView.BeginLoading();
            }
            else
            {
                EnterMainMenu();
            }
        }

        public void EnterMainMenu()
        {
            CleanupActiveRun();
            SetState(GameState.MainMenu);
            audioManager?.PlayMenuBgm();

            if (mainMenuView != null)
            {
                float bgm = audioManager != null ? audioManager.Settings.BgmVolume : 0.8f;
                float sfx = audioManager != null ? audioManager.Settings.SfxVolume : 0.8f;
                bool muted = audioManager != null && audioManager.Settings.IsMuted;
                mainMenuView.Bind(progression, bgm, sfx, muted);
            }
        }

        public void StartStage(StageId stageId)
        {
            CleanupActiveRun();
            activeStageId = stageId;

            GridSettings gridSettings = configRegistry != null && configRegistry.GridConfig != null
                ? configRegistry.GridConfig.ToSettings()
                : GridSettings.Default;

            List<PolyominoShape> shapePool = configRegistry != null && configRegistry.GridConfig != null
                ? configRegistry.GridConfig.BuildShapePool()
                : new List<PolyominoShape>();

            if (shapePool.Count == 0)
            {
                shapePool.Add(new PolyominoShape("Fallback_1x1", new[] { Vector2Int.zero }, new Color(0.95f, 0.55f, 0.25f)));
            }

            SkillSettings skillSettings = configRegistry != null && configRegistry.SkillConfig != null
                ? configRegistry.SkillConfig.ToSettings()
                : SkillSettings.Default;

            StageConfigSO stageConfig = configRegistry != null ? configRegistry.GetStageConfig(stageId) : null;
            StageData stageData = stageConfig != null
                ? stageConfig.ToStageData()
                : CreateFallbackStage(stageId);

            puzzleGrid = new PuzzleGrid(gridSettings.width, gridSettings.height);
            SmartPolyominoGenerator generator = new SmartPolyominoGenerator(shapePool, gridSettings);
            queueController = new BlockQueueController(puzzleGrid, generator, gridSettings);

            TanukiCombatant tanuki = new TanukiCombatant(
                progression.CurrentMaxHp,
                progression.CurrentAttackPower,
                progression.MaxUltiEnergy);

            combatSession = new CombatSession(
                stageData,
                tanuki,
                skillSettings,
                GameplayRunBinding.BuildSkillLevels(progression),
                tanukiX: 0f,
                enemySpawnX: enemySpawnX);

            runBinding = new GameplayRunBinding(stageId, puzzleGrid, queueController, combatSession, progression);

            puzzleGrid.CanClearLines = () => combatSession != null && combatSession.HasLivingEnemy;

            SubscribeRunFeedback();
            SetState(GameState.Playing);

            JuiceConfigSO juice = configRegistry != null ? configRegistry.JuiceConfig : null;
            if (puzzleGridView != null) puzzleGridView.Initialize(puzzleGrid, juice);
            if (blockQueueView != null) blockQueueView.Bind(queueController, puzzleGridView, juice);
            if (combatHudView != null) combatHudView.Bind(combatSession, juice, enemySpawnX);

            combatSession.OnEnemySpawned += HandleEnemySpawnedResolveGrid;

            if (tutorialOverlayView == null && gameplayRoot != null)
            {
                tutorialOverlayView = gameplayRoot.GetComponentInChildren<TutorialOverlayView>(true);
            }
            tutorialOverlayView?.Hide();

            bool shouldRunTutorial = stageId == StageId.Chapter1 && progression != null && !progression.IsTutorialCompleted;
            if (shouldRunTutorial)
            {
                tutorialBlockShape = ResolveTutorialSingleShape(shapePool);
                queueController.InitializeTutorialRound(out tutorialTargetCell);
                tutorialPhase = TutorialPhase.WaitingForEnemy;
            }
            else
            {
                tutorialPhase = TutorialPhase.None;
                queueController.InitializeRound(seedInitialBoard: true);
            }

            if (puzzleGridView != null) puzzleGridView.RefreshBoard();
            audioManager?.PlayStageBgm(stageId);
        }

        private void WirePersistentViews()
        {
            if (loadingView != null)
            {
                loadingView.OnStartClicked -= HandleLoadingStartClicked;
                loadingView.OnStartClicked += HandleLoadingStartClicked;
            }

            if (mainMenuView != null)
            {
                mainMenuView.OnPlayStageRequested -= StartStage;
                mainMenuView.OnPlayStageRequested += StartStage;
                mainMenuView.OnBgmVolumeChanged -= HandleBgmChanged;
                mainMenuView.OnBgmVolumeChanged += HandleBgmChanged;
                mainMenuView.OnSfxVolumeChanged -= HandleSfxChanged;
                mainMenuView.OnSfxVolumeChanged += HandleSfxChanged;
                mainMenuView.OnMuteChanged -= HandleMuteChanged;
                mainMenuView.OnMuteChanged += HandleMuteChanged;
                mainMenuView.OnButtonClicked -= HandleMenuButtonClick;
                mainMenuView.OnButtonClicked += HandleMenuButtonClick;
                mainMenuView.OnExitRequested -= HandleExitRequested;
                mainMenuView.OnExitRequested += HandleExitRequested;
            }

            if (blockQueueView != null)
            {
                blockQueueView.OnBlockPicked -= HandleBlockPicked;
                blockQueueView.OnBlockPicked += HandleBlockPicked;
                blockQueueView.OnBlockPlaced -= HandleBlockPlacedView;
                blockQueueView.OnBlockPlaced += HandleBlockPlacedView;
                blockQueueView.OnBlockDragEnded -= HandleBlockDragEnded;
                blockQueueView.OnBlockDragEnded += HandleBlockDragEnded;
            }

            if (combatHudView != null)
            {
                combatHudView.OnSoulReversalRequested -= HandleSoulReversalInput;
                combatHudView.OnSoulReversalRequested += HandleSoulReversalInput;
                combatHudView.OnRetryRequested -= HandleRetryRequested;
                combatHudView.OnRetryRequested += HandleRetryRequested;
                combatHudView.OnNextStageRequested -= HandleNextStageRequested;
                combatHudView.OnNextStageRequested += HandleNextStageRequested;
                combatHudView.OnReturnToMenuRequested -= EnterMainMenu;
                combatHudView.OnReturnToMenuRequested += EnterMainMenu;
                combatHudView.OnPauseRequested -= HandlePauseRequested;
                combatHudView.OnPauseRequested += HandlePauseRequested;
                combatHudView.OnResumeRequested -= HandleResumeRequested;
                combatHudView.OnResumeRequested += HandleResumeRequested;
                combatHudView.OnUpgradeRequested -= HandleUpgradeRequested;
                combatHudView.OnUpgradeRequested += HandleUpgradeRequested;
            }
        }

        private void SubscribeRunFeedback()
        {
            puzzleGrid.OnLinesCleared += HandleLinesClearedFeedback;
            queueController.OnRerolled += HandleRerolledFeedback;
            queueController.OnDeadlocked += HandleDeadlocked;
            combatSession.Tanuki.OnDamaged += HandleTanukiDamagedFeedback;
            combatSession.OnEnemyAttacked += HandleEnemyAttackedFeedback;
            combatSession.OnBasicAttackExecuted += HandleBasicAttackFeedback;
            combatSession.OnSkillTriggered += HandleSkillFeedback;
            combatSession.OnSoulReversalActivated += HandleSoulReversalFeedback;
            combatSession.OnShadowAttacked += HandleShadowAttackedFeedback;
            combatSession.OnCombatEnded += HandleCombatEndedView;
            
        }

        private void CleanupActiveRun()
        {
            if (deadlockRoutine != null)
            {
                StopCoroutine(deadlockRoutine);
                deadlockRoutine = null;
            }

            isPaused = false;
            tutorialPhase = TutorialPhase.None;
            tutorialOverlayView?.Hide();
            Time.timeScale = 1f;
            if (puzzleGrid != null) puzzleGrid.OnLinesCleared -= HandleLinesClearedFeedback;
            if (queueController != null) queueController.OnRerolled -= HandleRerolledFeedback;
            if (queueController != null) queueController.OnDeadlocked -= HandleDeadlocked;

            if (combatSession != null)
            {
                combatSession.Tanuki.OnDamaged -= HandleTanukiDamagedFeedback;
                combatSession.OnEnemyAttacked -= HandleEnemyAttackedFeedback;
                combatSession.OnBasicAttackExecuted -= HandleBasicAttackFeedback;
                combatSession.OnSkillTriggered -= HandleSkillFeedback;
                combatSession.OnSoulReversalActivated -= HandleSoulReversalFeedback;
                combatSession.OnShadowAttacked -= HandleShadowAttackedFeedback;
                combatSession.OnCombatEnded -= HandleCombatEndedView;
                combatSession.OnEnemySpawned -= HandleEnemySpawnedResolveGrid;
            }

            runBinding?.Dispose();
            runBinding = null;
            if (combatHudView != null) combatHudView.Unbind();
            if (blockQueueView != null) blockQueueView.Unbind();

            puzzleGrid = null;
            queueController = null;
            combatSession = null;
        }

        private void SetState(GameState nextState)
        {
            currentState = nextState;
            if (loadingView != null) loadingView.gameObject.SetActive(nextState == GameState.Loading);
            if (mainMenuView != null) mainMenuView.gameObject.SetActive(nextState == GameState.MainMenu);
            if (gameplayRoot != null)
            {
                bool inGameplay = nextState == GameState.Playing || nextState == GameState.StageClear || nextState == GameState.GameOver;
                gameplayRoot.SetActive(inGameplay);
            }
        }

        private void HandleLoadingStartClicked()
        {
            audioManager?.PlaySfx(SfxId.ButtonClick);
            EnterMainMenu();
        }

        private void HandleBgmChanged(float volume) => audioManager?.SetBgmVolume(volume);
        private void HandleSfxChanged(float volume) => audioManager?.SetSfxVolume(volume);
        private void HandleMuteChanged(bool muted) => audioManager?.SetMuted(muted);
        private void HandleMenuButtonClick() => audioManager?.PlaySfx(SfxId.ButtonClick);
        private void HandleBlockPicked()
        {
            audioManager?.PlaySfx(SfxId.BlockPick);
            if (tutorialPhase == TutorialPhase.WaitingForPlacement)
            {
                tutorialOverlayView?.SetDragging(true);
            }
        }

        private void HandleBlockDragEnded()
        {
            if (tutorialPhase == TutorialPhase.WaitingForPlacement)
            {
                tutorialOverlayView?.SetDragging(false);
            }
        }

        private void HandleBlockPlacedView(PlacementResult result, PolyominoShape shape)
        {
            audioManager?.PlaySfx(SfxId.BlockPlace);
            if (tutorialPhase == TutorialPhase.WaitingForPlacement && result.succeeded)
            {
                tutorialPhase = TutorialPhase.None;
                tutorialOverlayView?.Hide();
                progression?.MarkTutorialCompleted();
            }
        }
        private void HandleRerolledFeedback(int remaining) => audioManager?.PlaySfx(SfxId.RerollGacha);
        private void HandleSoulReversalInput() => combatSession?.TryActivateSoulReversal();
        private void HandleRetryRequested() => StartStage(activeStageId);
        private void HandlePauseRequested() => SetPaused(true);
        private void HandleResumeRequested() => SetPaused(false);

        private void SetPaused(bool paused)
        {
            if (paused && currentState != GameState.Playing) return;
            if (isPaused == paused) return;

            isPaused = paused;
            Time.timeScale = paused ? 0f : 1f;
            audioManager?.PlaySfx(SfxId.ButtonClick);
            combatHudView?.SetPauseOverlayVisible(paused);
        }

        private void HandleNextStageRequested()
        {
            if (activeStageId.IsEndless()) return;
            int nextIndex = (int)activeStageId + 1;
            int maxIndex = (int)StageId.Chapter6;
            StageId nextStage = (StageId)Mathf.Min(nextIndex, maxIndex);
            StartStage(nextStage);
        }

        private void HandleLinesClearedFeedback(PlacementResult result)
        {
            // Cek jendela waktu 5 detik
            if (Time.time - lastLineClearTime <= comboWindow)
            {
                currentAudioCombo = Mathf.Min(currentAudioCombo + 1, maxCombo);
            }
            else
            {
                currentAudioCombo = 1;
            }
            lastLineClearTime = Time.time;

            // Hitung pitch tangga nada Pentatonik (Do - Re - Mi - Sol - La)
            int noteIndex = Mathf.Clamp(currentAudioCombo - 1, 0, pentatonicSemitones.Length - 1);
            float pitch = Mathf.Pow(2f, pentatonicSemitones[noteIndex] / 12f);

            // Putar dengan pitch nada combo (tanpa jitter agar nada tetap presisi)
            audioManager?.PlaySfxWithPitch(SfxId.LineClear, pitch);

            float hitstop = configRegistry != null && configRegistry.JuiceConfig != null
                ? configRegistry.JuiceConfig.HitstopDuration
                : 0.03f;
            JuiceFeedback.PlayHitstop(this, hitstop);
        }

        private void HandleTanukiDamagedFeedback(float amount, float currentHp, float maxHp)
        {
            TriggerMicroShake(0.85f);
        }

        private void HandleEnemyAttackedFeedback(EnemyUnit enemy, float damage, string attackTag)
        {
            audioManager?.PlaySfx(AudioLibrarySO.GetEnemyAttackSfx(attackTag));
        }

        private void HandleBasicAttackFeedback(EnemyUnit target, float damage, int clearedLines)
        {
            audioManager?.PlaySfx(SfxId.HitImpact);
            TriggerMicroShake(0.6f);
        }

        private void HandleSkillFeedback(SkillTriggerInfo info)
        {
            audioManager?.PlaySfx(AudioLibrarySO.GetSkillSfx(info.skillType));
            if (info.skillType != SkillType.Heal) TriggerMicroShake(0.9f);
        }

        private void HandleSoulReversalFeedback(AlliedShadow shadow)
        {
            audioManager?.PlaySfx(SfxId.SoulReversal);
            TriggerMicroShake(1.1f);
            float hitstop = configRegistry != null && configRegistry.JuiceConfig != null
                ? configRegistry.JuiceConfig.HitstopDuration
                : 0.03f;
            JuiceFeedback.PlayHitstop(this, hitstop);
        }

        private void HandleShadowAttackedFeedback(AlliedShadow shadow, EnemyUnit target, float damage)
        {
            string tag = shadow.HasCopiedStats ? shadow.CopiedStats.attackTag : null;
            audioManager?.PlaySfx(AudioLibrarySO.GetEnemyAttackSfx(tag));
            TriggerMicroShake(0.55f);
        }

        private void HandleCombatEndedView(bool isVictory, int clearGold, int clearExp)
        {
            isPaused = false;
            Time.timeScale = 1f;
            SetState(isVictory ? GameState.StageClear : GameState.GameOver);
            audioManager?.PlaySfx(isVictory ? SfxId.StageClear : SfxId.GameOver);

            if (activeStageId.IsEndless())
            {
                int waveReached = combatSession != null ? combatSession.DisplayWaveNumber : 1;
                int bestWave = progression != null ? Mathf.Max(waveReached, progression.GetEndlessBestWave(activeStageId)) : waveReached;
                combatHudView?.ShowResult(
                    false,
                    0,
                    0,
                    hasNextStage: false,
                    customTitle: combatSession != null && combatSession.DefeatedByNoMoves ? "NO MOVES LEFT!" : "ENDLESS OVER",
                    customSubtitle: $"Wave Reached: {waveReached}\nBest: Wave {bestWave}");
                return;
            }

            bool hasNextStage = activeStageId < StageId.Chapter6;

            if (!isVictory && combatSession != null && combatSession.DefeatedByNoMoves)
            {
                combatHudView?.ShowResult(
                    false, 0, 0, hasNextStage,
                    customTitle: "NO MOVES LEFT!",
                    customSubtitle: "Your board is full. Try again!");
                return;
            }

            combatHudView?.ShowResult(isVictory, clearGold, clearExp, hasNextStage);
        }

        private void HandleUpgradeRequested()
        {
            EnterMainMenu();
            mainMenuView?.SelectTab(MenuTab.Upgrade);
        }

        private void HandleEnemySpawnedResolveGrid(EnemyUnit enemy)
        {
            if (puzzleGrid != null && puzzleGrid.ResolvePendingLines())
            {
                queueController?.RecheckPlayableMoves();
            }
        }

        private bool HasVisibleEnemyForTutorial()
        {
            if (combatSession == null || combatSession.ActiveEnemies.Count == 0) return false;
            EnemyUnit first = combatSession.ActiveEnemies[0];
            float visibleThresholdX = Mathf.Max(0.5f, enemySpawnX - TutorialEnemyVisibleOffset);
            return first.IsAlive && first.PositionX <= visibleThresholdX;
        }

        private void BeginTutorialPlacementPrompt()
        {
            if (puzzleGrid == null || queueController == null) return;

            tutorialPhase = TutorialPhase.WaitingForPlacement;
            puzzleGrid.RequiredPlacementOrigin = tutorialTargetCell;

            PolyominoShape shape = tutorialBlockShape ?? new PolyominoShape("Tutorial_1x1", new[] { Vector2Int.zero }, new Color(0.96f, 0.72f, 0.28f));
            queueController.RevealTutorialBlock(TutorialBlockSlotIndex, new QueuedBlock(shape, mysteryShardCellIndex: -1));

            RectTransform sourceRect = blockQueueView != null ? blockQueueView.GetSlotRect(TutorialBlockSlotIndex) : null;
            RectTransform targetRect = puzzleGridView != null ? puzzleGridView.GetCellRect(tutorialTargetCell.x, tutorialTargetCell.y) : null;
            tutorialOverlayView?.Show(sourceRect, targetRect);
        }

        private static PolyominoShape ResolveTutorialSingleShape(List<PolyominoShape> shapePool)
        {
            if (shapePool != null)
            {
                for (int i = 0; i < shapePool.Count; i++)
                {
                    if (shapePool[i] != null && shapePool[i].Cells.Count == 1)
                    {
                        return shapePool[i];
                    }
                }
            }

            return new PolyominoShape("Tutorial_1x1", new[] { Vector2Int.zero }, new Color(0.96f, 0.72f, 0.28f));
        }

        private void HandleDeadlocked()
        {
            if (tutorialPhase != TutorialPhase.None) return;
            if (deadlockRoutine != null) return;   // sudah dijadwalkan

            deadlockRoutine = StartCoroutine(DeadlockDefeatRoutine());
        }

        private System.Collections.IEnumerator DeadlockDefeatRoutine()
        {
            CombatSession session = combatSession;

            queueController?.SetInputAllowed(false);
            combatHudView?.ShowNoMovesBanner();

            float elapsed = 0f;
            while (elapsed < deadlockDefeatDelay)
            {
                if (session != combatSession) { deadlockRoutine = null; yield break; }
                if (!isPaused) elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            deadlockRoutine = null;
            if (session == combatSession && combatSession != null)
            {
                combatSession.ForceDefeat();
            }
        }

        private void HandleExitRequested()
        {
        #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
        #else
            Application.Quit();
        #endif
        }

        private void TriggerMicroShake(float scale)
        {
            if (shakeTarget == null) return;
            float intensity = (configRegistry != null && configRegistry.JuiceConfig != null
                ? configRegistry.JuiceConfig.CameraShakeIntensity
                : 0.12f) * scale;
            float duration = configRegistry != null && configRegistry.JuiceConfig != null
                ? configRegistry.JuiceConfig.CameraShakeDuration
                : 0.12f;

            JuiceFeedback.PlayCameraShake(this, shakeTarget, intensity, duration);
        }

        private static StageData CreateFallbackStage(StageId stageId)
        {
            bool isSea = stageId.IsSeaStage();
            EnemyStats creep = isSea
                ? new EnemyStats("Amabie", "Amabie", false, AttackType.Ranged, "WaterSplash", 64f, 9f, 1.32f, 4.8f, 2.2f, 10, 7)
                : new EnemyStats("Kodama", "Kodama", false, AttackType.Melee, "Headbutt", 36f, 6f, 1.45f, 1.2f, 1.6f, 6, 4);
            EnemyStats regionBoss = isSea
                ? new EnemyStats("Umibozu", "Umibozu", true, AttackType.Ranged, "TentacleSlam", 560f, 24f, 1.1f, 7.0f, 1.8f, 80, 50)
                : new EnemyStats("Tengu", "Tengu", true, AttackType.Ranged, "WindSlash", 300f, 18f, 1.2f, 5.8f, 1.9f, 45, 30);

            if (stageId.IsEndless())
            {
                string title = isSea ? "Endless: Sea" : "Endless: Forest";
                EndlessWaveConfig endlessConfig = new EndlessWaveConfig(creep, regionBoss);
                return new StageData(stageId, title, Array.Empty<WaveDefinition>(), regionBoss, 0, 0, bossDelayBeforeSpawn: 3f, isEndless: true, endlessConfig: endlessConfig);
            }

            bool isBossChapter = stageId == StageId.Chapter3 || stageId == StageId.Chapter6;
            EnemyStats? boss = isBossChapter ? (EnemyStats?)regionBoss : null;

            WaveDefinition[] waves =
            {
                new WaveDefinition(creep, 2, 1.6f, 0.5f),
                new WaveDefinition(creep, 3, 1.5f, 1.8f),
                new WaveDefinition(creep, 3, 1.4f, 1.8f),
                new WaveDefinition(creep, 4, 1.3f, 2.0f)
            };

            return new StageData(stageId, stageId.ToString(), waves, boss, 35, 24);
        }
    }
}
