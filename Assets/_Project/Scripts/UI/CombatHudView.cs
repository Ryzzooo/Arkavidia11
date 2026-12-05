using System;
using System.Collections.Generic;
using PrimeTween;
using TMPro;
using UnityEngine;
using YokaiBlast.Combat;
using YokaiBlast.Core;
using YokaiBlast.Animation;

namespace YokaiBlast.UI
{
    public sealed class CombatHudView : MonoBehaviour
    {
        private sealed class EnemyVisualHandle
        {
            public RectTransform root;
            public UnityEngine.UI.Image bodyImage;
            public UnityEngine.UI.Image hpFill;
            public Color baseColor;
            public SpriteStateAnimator animator;
            public float lastX;
            public Vector2 formationOffset;
            public Vector2 attackOffset;
            public Coroutine attackRoutine;
        }

        [Header("Combat Arena (Top)")]
        [SerializeField] private RectTransform arenaRect;
        [SerializeField] private GameObject defaultArenaGround;
        [SerializeField] private UIScrollingParallax forestParallax;
        [SerializeField] private UIScrollingParallax seaParallax;
        [SerializeField] private RectTransform tanukiBoatRect;
        [SerializeField] private Vector2 tanukiBoatOffset = Vector2.zero;
        [SerializeField] private TMP_Text waveStatusLabel;
        [SerializeField] private RectTransform tanukiRect;
        [SerializeField] private UnityEngine.UI.Image tanukiImage;
        [SerializeField] private GameObject enemyUnitPrefab;
        [SerializeField] private Sprite[] meleeHitVfxFrames;
        [SerializeField] private Sprite[] windSlashVfxFrames;
        [SerializeField] private Sprite[] waterSplashVfxFrames;
        [SerializeField] private Sprite[] tentacleSlamVfxFrames;
        [SerializeField] private Sprite tomatoProjectileSprite;
        [SerializeField] private Sprite tomatoSplatSprite;
        [SerializeField] private RectTransform shadowRect;
        [SerializeField] private TMP_Text shadowLabel;
        [SerializeField] private GameObject bossBarRoot;
        [SerializeField] private UnityEngine.UI.Image bossHpFill;
        [SerializeField] private TMP_Text bossHpLabel;

        [Header("Tanuki Stat (Bottom Left)")]
        [SerializeField] private UnityEngine.UI.Image tanukiHpFill;
        [SerializeField] private TMP_Text tanukiHpLabel;
        [SerializeField] private UnityEngine.UI.Image ultiGaugeFill;
        [SerializeField] private TMP_Text ultiGaugeLabel;
        [SerializeField] private UnityEngine.UI.Button soulReversalButton;

        [Header("Stage Result Overlay")]
        [SerializeField] private GameObject resultOverlayRoot;
        [SerializeField] private TMP_Text resultTitleLabel;
        [SerializeField] private TMP_Text resultRewardLabel;
        [SerializeField] private UnityEngine.UI.Button retryButton;
        [SerializeField] private UnityEngine.UI.Button nextStageButton;
        [SerializeField] private UnityEngine.UI.Button menuButton;

        [Header("Pause Overlay")]
        [SerializeField] private UnityEngine.UI.Button pauseButton;
        [SerializeField] private GameObject pauseOverlayRoot;
        [SerializeField] private RectTransform pauseCardRect;
        [SerializeField] private UnityEngine.UI.Button pauseContinueButton;
        [SerializeField] private UnityEngine.UI.Button pauseMenuButton;

        private readonly Dictionary<int, EnemyVisualHandle> enemyVisuals = new Dictionary<int, EnemyVisualHandle>();

        private const string WindSlashTag = "WindSlash";
        private const string WaterSplashTag = "WaterSplash";
        private const string TentacleSlamTag = "TentacleSlam";
        private static readonly Color TanukiHitFlashColor = new Color(1f, 0.28f, 0.28f, 1f);
        private static readonly Color WaterSplashTint = new Color(0.75f, 0.96f, 1f, 1f);
        private static readonly Color UltiReadyGlowColor = new Color(1f, 0.84f, 0.24f, 1f);
        private static readonly Color UltiActiveGlowColor = new Color(0.75f, 0.35f, 1f, 1f);
        private static readonly Color UltiChargingBorderColor = new Color(0.65f, 0.65f, 0.65f, 1f);
        private static readonly Color UltiReadyLabelColor = new Color(0.78f, 0.40f, 0.04f, 1f);
        private static readonly Color UltiActiveLabelColor = new Color(0.45f, 0.16f, 0.85f, 1f);
        private static readonly Vector2[] SquadFormationOffsets =
        {
            Vector2.zero,
            new Vector2(64f, 8f),
            new Vector2(128f, 2f),
            new Vector2(32f, -6f)
        };
        private const float LowHpThreshold = 0.15f;
        private static readonly Color LowHpVignetteColor = new Color(0.85f, 0.05f, 0.05f, 1f);

        [Header("Low HP Vignette")]
        [SerializeField] private Sprite lowHpVignetteSprite;      // opsional
        [SerializeField, Range(0f, 1f)] private float lowHpMaxAlpha = 0.55f;
        [SerializeField] private float lowHpPulseSpeed = 2.2f;    // makin kecil makin lambat

        private UnityEngine.UI.Image lowHpVignette;
        private bool isLowHp;

        private CombatSession session;
        private JuiceConfigSO juiceConfig;
        private Color tanukiBaseColor = Color.white;
        private bool hasTanukiBaseColor;
        private Coroutine tanukiHitRoutine;
        private RectTransform vfxRoot;
        private SpriteStateAnimator tanukiAnimator;
        private SpriteStateAnimator shadowAnimator; 
        private Vector2 tanukiHomeAnchoredPos;
        private bool hasTanukiHomePos;
        private bool wasInWaveTransition;
        private UIScrollingParallax activeParallax;
        private bool isSeaStage;
        private float seaBobTime;
        private Tween pauseCardTween;
        private float spawnX = 10f;
        private int lastDisplayedWave = -1;
        private bool lastDisplayedBossState;
        private bool lastDisplayedTransitionState;
        private int lastDisplayedTransitionSecond = -1;
        private UnityEngine.UI.Image ultiBorderImage;
        private UnityEngine.UI.Image ultiGlowRing;
        private Color ultiLabelBaseColor = Color.white;
        private bool hasUltiLabelBaseColor;
        private bool isUltiReady;
        private bool isUltiActive;
        private string menuButtonDefaultText;

        public event Action OnSoulReversalRequested;
        public event Action OnRetryRequested;
        public event Action OnNextStageRequested;
        public event Action OnReturnToMenuRequested;
        public event Action OnPauseRequested;
        public event Action OnResumeRequested;
        public event Action OnUpgradeRequested;

        public void ConfigureReferences(
            RectTransform arena,
            RectTransform tanukiTransform,
            UnityEngine.UI.Image tanukiImg,
            RectTransform shadowTransform,
            TMP_Text shadowTxt,
            GameObject bossRoot,
            UnityEngine.UI.Image bossFill,
            TMP_Text bossLabel,
            UnityEngine.UI.Image hpFill,
            TMP_Text hpLabel,
            UnityEngine.UI.Image ultiFill,
            TMP_Text ultiLabel,
            UnityEngine.UI.Button ultiBtn,
            GameObject resultRoot,
            TMP_Text resultTitle,
            TMP_Text resultReward,
            UnityEngine.UI.Button retryBtn,
            UnityEngine.UI.Button nextBtn,
            UnityEngine.UI.Button mainMenuBtn)
        {
            arenaRect = arena;
            tanukiRect = tanukiTransform;
            tanukiImage = tanukiImg;
            shadowRect = shadowTransform;
            shadowLabel = shadowTxt;
            bossBarRoot = bossRoot;
            bossHpFill = bossFill;
            bossHpLabel = bossLabel;
            tanukiHpFill = hpFill;
            tanukiHpLabel = hpLabel;
            ultiGaugeFill = ultiFill;
            ultiGaugeLabel = ultiLabel;
            soulReversalButton = ultiBtn;
            resultOverlayRoot = resultRoot;
            resultTitleLabel = resultTitle;
            resultRewardLabel = resultReward;
            retryButton = retryBtn;
            nextStageButton = nextBtn;
            menuButton = mainMenuBtn;
        }

        public void Bind(CombatSession combatSession, JuiceConfigSO config, float arenaSpawnX = 10f)
        {
            if (!hasTanukiBaseColor && tanukiImage != null)
            {
                tanukiBaseColor = tanukiImage.color;
                hasTanukiBaseColor = true;
            }
            Unbind();

            session = combatSession;
            juiceConfig = config;
            spawnX = Mathf.Max(1f, arenaSpawnX);
            ApplyStageBackground();
            if (tanukiRect != null)
            {
                if (tanukiAnimator == null) tanukiAnimator = tanukiRect.GetComponent<SpriteStateAnimator>();
                if (!hasTanukiHomePos)
                {
                    tanukiHomeAnchoredPos = tanukiRect.anchoredPosition;
                    hasTanukiHomePos = true;
                }
                ResetTanukiPose();
            }

            WireButton(soulReversalButton, () => OnSoulReversalRequested?.Invoke());
            EnsureUltiFeedbackVisuals();
            WireButton(retryButton, () => OnRetryRequested?.Invoke());
            WireButton(nextStageButton, () => OnNextStageRequested?.Invoke());
            WireButton(menuButton, () => OnReturnToMenuRequested?.Invoke());
            WireButton(pauseButton, () => OnPauseRequested?.Invoke());
            WireButton(pauseContinueButton, () => OnResumeRequested?.Invoke());
            WireButton(pauseMenuButton, () => OnReturnToMenuRequested?.Invoke());

            if (bossBarRoot != null) bossBarRoot.SetActive(false);
            if (shadowRect != null) shadowRect.gameObject.SetActive(false);
            if (resultOverlayRoot != null) resultOverlayRoot.SetActive(false);
            if (pauseButton != null) pauseButton.gameObject.SetActive(true);
            SetPauseOverlayVisible(false);

            if (session != null)
            {
                session.BasicAttackDelay = tanukiAnimator != null
                    ? tanukiAnimator.GetClipDuration(SpriteAnimState.Attack)
                    : 0f;
            }

            Debug.Log($"[HUD] animator={(tanukiAnimator != null)} delay={session.BasicAttackDelay}");

            if (session == null) return;

            session.Tanuki.OnDamaged += HandleTanukiDamaged;
            session.Tanuki.OnHealed += HandleTanukiHealed;
            session.Tanuki.OnUltiChanged += HandleUltiChanged;
            session.OnEnemySpawned += HandleEnemySpawned;
            session.OnBossSpawned += HandleBossSpawned;
            session.OnEnemyKilled += HandleEnemyKilled;
            session.OnBasicAttackExecuted += HandleBasicAttack;
            session.OnSkillTriggered += HandleSkillTriggered;
            session.OnSoulReversalActivated += HandleSoulReversalActivated;
            session.OnShadowAttacked += HandleShadowAttacked;
            session.OnSoulReversalEnded += HandleSoulReversalEnded;
            session.OnWaveTransitionStarted += HandleWaveTransitionStarted;
            session.OnWaveTransitionEnded += HandleWaveTransitionEnded;
            session.OnBasicAttackStarted += HandleBasicAttackStarted;
            session.OnSkillStarted += HandleSkillStarted;

            RefreshTanukiBars();
            lastDisplayedWave = -1;
            lastDisplayedBossState = false;
            lastDisplayedTransitionState = false;
            lastDisplayedTransitionSecond = -1;
            wasInWaveTransition = false;
            RefreshWaveLabel();
            HandleUltiChanged(session.Tanuki.UltiEnergy, session.Tanuki.MaxUltiEnergy, session.Tanuki.IsUltiReady);
        }

        public void Unbind()
        {
            if (session != null)
            {
                session.Tanuki.OnDamaged -= HandleTanukiDamaged;
                session.Tanuki.OnHealed -= HandleTanukiHealed;
                session.Tanuki.OnUltiChanged -= HandleUltiChanged;
                session.OnEnemySpawned -= HandleEnemySpawned;
                session.OnBossSpawned -= HandleBossSpawned;
                session.OnEnemyKilled -= HandleEnemyKilled;
                session.OnBasicAttackExecuted -= HandleBasicAttack;
                session.OnSkillTriggered -= HandleSkillTriggered;
                session.OnSoulReversalActivated -= HandleSoulReversalActivated;
                session.OnShadowAttacked -= HandleShadowAttacked;
                session.OnSoulReversalEnded -= HandleSoulReversalEnded;
                session.OnWaveTransitionStarted -= HandleWaveTransitionStarted;
                session.OnWaveTransitionEnded -= HandleWaveTransitionEnded;
                session.OnBasicAttackStarted -= HandleBasicAttackStarted;
                session.OnSkillStarted -= HandleSkillStarted;
                session = null;
            }

            if (activeParallax != null) activeParallax.SetScrolling(false);
            activeParallax = null;
            isSeaStage = false;
            tanukiHitRoutine = null;
            if (this == null)
            {
                enemyVisuals.Clear();
                vfxRoot = null;
                return;
            }

            StopAllCoroutines();
            if (vfxRoot != null)
            {
                Destroy(vfxRoot.gameObject);
                vfxRoot = null;
            }
            if (hasTanukiBaseColor && tanukiImage != null) tanukiImage.color = tanukiBaseColor;
            isUltiReady = false;
            isUltiActive = false;
            if (ultiGlowRing != null) ultiGlowRing.enabled = false;
            isLowHp = false;
            if (lowHpVignette != null) lowHpVignette.enabled = false;
            if (soulReversalButton != null) soulReversalButton.transform.localScale = Vector3.one;
            SetPauseOverlayVisible(false);
            ResetTanukiPose();
            ClearEnemyVisuals();
        }

        public void SetPauseOverlayVisible(bool visible)
        {
            if (pauseCardTween.isAlive) pauseCardTween.Stop();
            if (pauseOverlayRoot != null) pauseOverlayRoot.SetActive(visible);
            if (visible && pauseCardRect != null)
            {
                Vector3 start = Vector3.one * 0.92f;
                pauseCardRect.localScale = start;
                pauseCardTween = Tween.Scale(pauseCardRect, start, Vector3.one, 0.16f, Ease.OutCubic, useUnscaledTime: true);
            }
        }

        public void ShowResult(bool isVictory, int stageGold, int stageExp, bool hasNextStage)
        {
            isLowHp = false;
            if (lowHpVignette != null) lowHpVignette.enabled = false;
            SetPauseOverlayVisible(false);
            if (pauseButton != null) pauseButton.gameObject.SetActive(false);
            if (resultOverlayRoot != null) resultOverlayRoot.SetActive(true);
            if (resultTitleLabel != null) resultTitleLabel.text = isVictory ? "STAGE CLEAR!" : "DEFEAT";
            if (resultRewardLabel != null)
            {
                resultRewardLabel.text = isVictory
                    ? $"Clear Bonus: +{stageGold} Gold  |  +{stageExp} EXP"
                    : "Upgrade your stats or skills and try again!";
            }

            if (nextStageButton != null) nextStageButton.gameObject.SetActive(isVictory && hasNextStage);

            if (menuButton != null)
            {
                TMP_Text menuLabel = menuButton.GetComponentInChildren<TMP_Text>(true);
                if (menuLabel != null)
                {
                    if (menuButtonDefaultText == null) menuButtonDefaultText = menuLabel.text;
                    menuLabel.text = isVictory ? menuButtonDefaultText : "UPGRADE";
                }

                if (isVictory)
                    WireButton(menuButton, () => OnReturnToMenuRequested?.Invoke());
                else
                    WireButton(menuButton, () => OnUpgradeRequested?.Invoke());
            }
        }

        private void LateUpdate()
        {
            if (session == null || arenaRect == null) return;
            if (isSeaStage) seaBobTime += Time.deltaTime;

            IReadOnlyList<EnemyUnit> enemies = session.ActiveEnemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                EnemyUnit enemy = enemies[i];
                if (!enemyVisuals.TryGetValue(enemy.RuntimeId, out EnemyVisualHandle visual)) continue;

                visual.root.anchoredPosition = GetEnemyAnchoredPos(enemy, visual);

                if (visual.animator != null)
                {
                    bool moving = Mathf.Abs(enemy.PositionX - visual.lastX) > 0.0001f;
                    visual.animator.SetBaseState(moving ? SpriteAnimState.Walk : SpriteAnimState.Idle);
                    visual.lastX = enemy.PositionX;
                }

                if (visual.hpFill != null) visual.hpFill.fillAmount = enemy.CurrentHp / enemy.MaxHp;

                if (visual.bodyImage != null)
                {
                    if (enemy.StatusEffects.HasEffect(StatusEffectType.Burn))
                    {
                        visual.bodyImage.color = Color.Lerp(visual.baseColor, new Color(1f, 0.35f, 0.1f, 1f), 0.55f);
                    }
                    else if (enemy.StatusEffects.HasEffect(StatusEffectType.Slow))
                    {
                        visual.bodyImage.color = Color.Lerp(visual.baseColor, new Color(0.25f, 0.75f, 1f, 1f), 0.55f);
                    }
                    else
                    {
                        visual.bodyImage.color = visual.baseColor;
                    }
                }
            }

            UpdateTanukiExploreAnimation();
            UpdateTanukiBoatBob();
            UpdateUltiGlowPulse();
            UpdateLowHpPulse(); 
            RefreshWaveLabel();

            if (session.ActiveBoss != null && bossHpFill != null)
            {
                bossHpFill.fillAmount = Mathf.Clamp01(session.ActiveBoss.CurrentHp / session.ActiveBoss.MaxHp);
                if (bossHpLabel != null)
                {
                    bossHpLabel.text = $"{session.ActiveBoss.Stats.displayName}  {Mathf.CeilToInt(session.ActiveBoss.CurrentHp)}/{Mathf.CeilToInt(session.ActiveBoss.MaxHp)}";
                }
            }
        }

        private void OnDestroy()
        {
            Unbind();
        }

        private void RefreshWaveLabel()
        {
            if (waveStatusLabel == null || session == null) return;

            bool inTransition = session.IsInWaveTransition;
            int transitionSecond = inTransition ? Mathf.CeilToInt(session.WaveTransitionRemaining) : -1;
            int currentWave = session.DisplayWaveNumber;
            bool isBossActive = session.IsBossSpawned;

            if (currentWave == lastDisplayedWave
                && isBossActive == lastDisplayedBossState
                && inTransition == lastDisplayedTransitionState
                && transitionSecond == lastDisplayedTransitionSecond)
            {
                return;
            }

            lastDisplayedWave = currentWave;
            lastDisplayedBossState = isBossActive;
            lastDisplayedTransitionState = inTransition;
            lastDisplayedTransitionSecond = transitionSecond;

            if (inTransition)
            {
                string nextTarget = session.IsNextTransitionBoss
                    ? "BOSS"
                    : $"Wave {currentWave}/{session.TotalWaves}";
                waveStatusLabel.text = $"{session.Stage.StageName}\n Next: {nextTarget} ({transitionSecond}s)";
                return;
            }

            waveStatusLabel.text = isBossActive && session.ActiveBoss != null
                ? $"{session.Stage.StageName}   |   BOSS: {session.ActiveBoss.Stats.displayName}"
                : $"{session.Stage.StageName}   |   Wave {currentWave}/{session.TotalWaves}";
        }

        private void HandleWaveTransitionStarted(int nextWaveNumber, bool isNextBoss, float duration)
        {
            if (arenaRect == null) return;

            string banner = isNextBoss
                ? "WAVE CLEAR! APPROACHING BOSS..."
                : $"WAVE CLEAR! EXPLORING TO WAVE {nextWaveNumber}...";
            Color color = isNextBoss
                ? new Color(1f, 0.55f, 0.25f)
                : new Color(0.45f, 0.95f, 0.72f);
            JuiceFeedback.SpawnFloatingText(this, GetVfxRoot(), new Vector2(0f, 52f), banner, color, 26f, 1.3f);
        }

        private void HandleWaveTransitionEnded()
        {
            ResetTanukiPose();
            RefreshWaveLabel();
        }

        private void UpdateTanukiExploreAnimation()
        {
            if (tanukiRect == null || arenaRect == null || session == null) return;

            if (!session.IsInWaveTransition)
            {
                if (wasInWaveTransition) ResetTanukiPose();
                return;
            }

            float progress = session.WaveTransitionProgress;
            // Ease-in -> cruise -> ease-out so world scroll reaches 0 right as Tanuki settles back to Idle.
            float scrollFactor = progress < 0.18f
                ? Mathf.SmoothStep(0f, 1f, progress / 0.18f)
                : (progress <= 0.76f ? 1f : Mathf.SmoothStep(1f, 0f, Mathf.Clamp01((progress - 0.76f) / 0.19f)));

            if (activeParallax != null && activeParallax.gameObject.activeSelf)
            {
                activeParallax.SetScrollFactor(scrollFactor);
            }

            float leadT = progress < 0.22f
                ? Mathf.SmoothStep(0f, 1f, progress / 0.22f)
                : Mathf.SmoothStep(1f, 0f, Mathf.Clamp01((progress - 0.22f) / 0.72f));
            tanukiRect.anchoredPosition = new Vector2(tanukiHomeAnchoredPos.x + (leadT * 44f), tanukiHomeAnchoredPos.y);

            if (tanukiAnimator != null)
            {
                tanukiAnimator.SetBaseState(!isSeaStage && progress < 0.94f ? SpriteAnimState.Walk : SpriteAnimState.Idle);
            }
            wasInWaveTransition = true;
        }

        private void ResetTanukiPose()
        {
            wasInWaveTransition = false;
            if (activeParallax != null) activeParallax.SetScrolling(false);
            if (tanukiAnimator != null) tanukiAnimator.SetBaseState(SpriteAnimState.Idle);
            if (tanukiRect == null || !hasTanukiHomePos) return;

            tanukiRect.anchoredPosition = tanukiHomeAnchoredPos;
            tanukiRect.localRotation = Quaternion.identity;
            if (tanukiBoatRect != null && isSeaStage)
            {
                tanukiBoatRect.anchoredPosition = tanukiHomeAnchoredPos + tanukiBoatOffset;
                tanukiBoatRect.localRotation = Quaternion.identity;
            }
        }

        private void UpdateTanukiBoatBob()
        {
            if (!isSeaStage || tanukiRect == null || !hasTanukiHomePos) return;

            float bobY = Mathf.Sin(seaBobTime * 1.7f) * 5.5f;
            float tiltZ = Mathf.Cos(seaBobTime * 1.7f) * 3.5f;

            // Preserve X from hit recoil or wave walk while bobbing vertically with the sea waves.
            tanukiRect.anchoredPosition = new Vector2(tanukiRect.anchoredPosition.x, tanukiHomeAnchoredPos.y + bobY);
            tanukiRect.localRotation = Quaternion.Euler(0f, 0f, tiltZ);

            if (tanukiBoatRect != null)
            {
                tanukiBoatRect.anchoredPosition = tanukiRect.anchoredPosition + tanukiBoatOffset;
                tanukiBoatRect.localRotation = tanukiRect.localRotation;
            }
        }

        private void RefreshTanukiBars()
        {
            if (session == null) return;
            float hp = session.Tanuki.CurrentHp;
            float maxHp = session.Tanuki.MaxHp;

            if (tanukiHpFill != null) tanukiHpFill.fillAmount = Mathf.Clamp01(hp / maxHp);
            if (tanukiHpLabel != null) tanukiHpLabel.text = $"HP {Mathf.CeilToInt(hp)}/{Mathf.CeilToInt(maxHp)}";
            UpdateLowHpState();
        }

        private void HandleTanukiDamaged(float amount, float currentHp, float maxHp)
        {
            RefreshTanukiBars();
            tanukiAnimator?.PlayOneShot(SpriteAnimState.Hurt);

            // Reset any in-flight recoil so rapid multi-enemy hits cannot drift Tanuki off home X.
            if (tanukiHitRoutine != null)
            {
                StopCoroutine(tanukiHitRoutine);
                if (hasTanukiBaseColor && tanukiImage != null) tanukiImage.color = tanukiBaseColor;
                if (tanukiRect != null && hasTanukiHomePos)
                {
                    tanukiRect.anchoredPosition = new Vector2(tanukiHomeAnchoredPos.x, tanukiRect.anchoredPosition.y);
                }
            }

            float flash = juiceConfig != null ? juiceConfig.HitFlashDuration : 0.08f;
            float recoil = juiceConfig != null ? -juiceConfig.HitKnockbackDistance * 80f : -14f;
            tanukiHitRoutine = JuiceFeedback.PlayHitFlashAndRecoil(this, tanukiImage, tanukiRect, tanukiBaseColor, Mathf.Max(flash, 0.25f), recoil, TanukiHitFlashColor);

            if (arenaRect != null && tanukiRect != null)
            {
                Vector2 tanukiPopupPos = new Vector2((-arenaRect.rect.width * 0.5f) + tanukiRect.anchoredPosition.x, (-arenaRect.rect.height * 0.22f) + 120f);
                JuiceFeedback.SpawnFloatingText(this, GetVfxRoot(), tanukiPopupPos, $"-{Mathf.CeilToInt(amount)}", new Color(1f, 0.35f, 0.35f));
            }
        }

        private void HandleTanukiHealed(float amount, float currentHp, float maxHp)
        {
            RefreshTanukiBars();
            if (arenaRect != null && tanukiRect != null)
            {
                Vector2 tanukiPopupPos = new Vector2((-arenaRect.rect.width * 0.5f) + tanukiRect.anchoredPosition.x, (-arenaRect.rect.height * 0.22f) + 125f);
                JuiceFeedback.SpawnFloatingText(this, GetVfxRoot(), tanukiPopupPos, $"+{Mathf.CeilToInt(amount)} HP", new Color(0.35f, 1f, 0.55f));
            }
        }

        private void HandleUltiChanged(float current, float max, bool isReady)
        {
            RefreshUltiVisuals();
        }

        private void EnsureUltiFeedbackVisuals()
        {
            if (!hasUltiLabelBaseColor && ultiGaugeLabel != null)
            {
                ultiLabelBaseColor = ultiGaugeLabel.color;
                hasUltiLabelBaseColor = true;
            }
            if (soulReversalButton == null) return;

            if (ultiBorderImage == null)
            {
                Transform borderTf = soulReversalButton.transform.Find("Border");
                if (borderTf != null) ultiBorderImage = borderTf.GetComponent<UnityEngine.UI.Image>();
            }

            if (ultiGlowRing == null && ultiGaugeFill != null && ultiGaugeFill.sprite != null && soulReversalButton.transform.parent != null)
            {
                RectTransform btnRect = soulReversalButton.GetComponent<RectTransform>();
                GameObject go = new GameObject("UltiGlowOutline", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                RectTransform rect = go.GetComponent<RectTransform>();
                rect.SetParent(soulReversalButton.transform.parent, false);
                rect.SetSiblingIndex(soulReversalButton.transform.GetSiblingIndex());
                rect.anchorMin = btnRect.anchorMin;
                rect.anchorMax = btnRect.anchorMax;
                rect.pivot = btnRect.pivot;
                rect.anchoredPosition = btnRect.anchoredPosition;
                rect.sizeDelta = btnRect.sizeDelta + new Vector2(24f, 24f);

                ultiGlowRing = go.GetComponent<UnityEngine.UI.Image>();
                ultiGlowRing.sprite = ultiGaugeFill.sprite;
                ultiGlowRing.raycastTarget = false;
                ultiGlowRing.enabled = false;
            }
        }

        private void RefreshUltiVisuals()
        {
            if (session == null) return;

            float current = session.Tanuki.UltiEnergy;
            float max = session.Tanuki.MaxUltiEnergy;
            float progress = Mathf.Clamp01(current / Mathf.Max(1f, max));
            isUltiActive = session.ActiveShadow != null && session.ActiveShadow.IsActive;
            isUltiReady = session.Tanuki.IsUltiReady && !isUltiActive;

            // Fill is a dark cooldown veil over the icon: sweep 1 -> 0 so ready reveals the bright icon.
            if (ultiGaugeFill != null) ultiGaugeFill.fillAmount = isUltiReady ? 0f : (1f - progress);
            if (soulReversalButton != null) soulReversalButton.interactable = isUltiReady;
            if (ultiBorderImage != null)
            {
                ultiBorderImage.color = isUltiActive
                    ? new Color(0.85f, 0.58f, 1f, 1f)
                    : (isUltiReady ? Color.white : UltiChargingBorderColor);
            }
            if (ultiGlowRing != null) ultiGlowRing.enabled = isUltiReady || isUltiActive;
            if (!isUltiReady && !isUltiActive)
            {
                if (soulReversalButton != null) soulReversalButton.transform.localScale = Vector3.one;
                if (ultiGlowRing != null) ultiGlowRing.rectTransform.localScale = Vector3.one;
            }

            if (ultiGaugeLabel != null)
            {
                if (isUltiActive)
                {
                    ultiGaugeLabel.text = $"SOUL ACTIVE! ({session.ActiveShadow.RemainingAttacks}x)";
                    ultiGaugeLabel.color = UltiActiveLabelColor;
                }
                else if (isUltiReady)
                {
                    ultiGaugeLabel.text = "SOUL REVERSAL READY!";
                    ultiGaugeLabel.color = UltiReadyLabelColor;
                }
                else
                {
                    ultiGaugeLabel.text = $"SOUL REVERSAL {Mathf.FloorToInt(current)}/{Mathf.FloorToInt(max)}";
                    if (hasUltiLabelBaseColor) ultiGaugeLabel.color = ultiLabelBaseColor;
                }
            }
        }

        private void UpdateUltiGlowPulse()
        {
            if (ultiGlowRing == null || (!isUltiReady && !isUltiActive)) return;

            float speed = isUltiActive ? 6f : 5f;
            float pulse = 0.5f + (0.5f * Mathf.Sin(Time.unscaledTime * speed));
            Color baseGlow = isUltiActive ? UltiActiveGlowColor : UltiReadyGlowColor;
            baseGlow.a = Mathf.Lerp(isUltiActive ? 0.72f : 0.65f, 1f, pulse);
            ultiGlowRing.color = baseGlow;

            Vector3 btnScale = isUltiReady ? Vector3.one * Mathf.Lerp(1f, 1.06f, pulse) : Vector3.one;
            if (soulReversalButton != null) soulReversalButton.transform.localScale = btnScale;
            ultiGlowRing.rectTransform.localScale = btnScale * Mathf.Lerp(1f, 1.04f, pulse);
        }

        private void HandleEnemySpawned(EnemyUnit enemy)
        {
            GameObject prefab = enemy.Stats.unitPrefab != null ? enemy.Stats.unitPrefab : enemyUnitPrefab;
            if (arenaRect == null || prefab == null) return;

            GameObject go = Instantiate(prefab, arenaRect, false);
            go.name = $"Enemy_{enemy.Stats.enemyId}_{enemy.RuntimeId}";

            RectTransform rect = go.GetComponent<RectTransform>();
            if (tanukiRect != null) rect.SetSiblingIndex(tanukiRect.GetSiblingIndex());
            rect.pivot = new Vector2(0.5f, 0f);
            if (!Mathf.Approximately(enemy.Stats.minSpawnScale, 1f) || !Mathf.Approximately(enemy.Stats.maxSpawnScale, 1f))
            {
                rect.sizeDelta *= UnityEngine.Random.Range(enemy.Stats.minSpawnScale, enemy.Stats.maxSpawnScale);
            }
            Vector2 offset = enemy.IsBoss
                ? Vector2.zero
                : SquadFormationOffsets[Mathf.Abs(enemy.RuntimeId - 1) % SquadFormationOffsets.Length];
            offset.y += rect.anchoredPosition.y;
            rect.anchoredPosition = MapLaneXToArena(enemy.PositionX) + offset;

            UnityEngine.UI.Image body = go.GetComponent<UnityEngine.UI.Image>();
            if (body != null) body.raycastTarget = false;

            Transform fillTf = rect.Find("HpBarBg/HpFill");
            UnityEngine.UI.Image fillImg = fillTf != null ? fillTf.GetComponent<UnityEngine.UI.Image>() : null;

            enemy.OnDamaged += HandleEnemyDamaged;

            SpriteStateAnimator anim = go.GetComponent<SpriteStateAnimator>();
            if (enemy.Stats.animationSet != null)
            {
                if (anim == null) anim = go.AddComponent<SpriteStateAnimator>();
                anim.Initialize(enemy.Stats.animationSet);
                if (body != null)
                {
                    body.color = Color.white;
                    body.preserveAspect = true;
                }
                enemy.AttackWindup = anim.GetClipDuration(SpriteAnimState.Attack);
            }

            if (enemy.Stats.attackTag == TentacleSlamTag && enemy.AttackWindup <= 0f && tentacleSlamVfxFrames != null && tentacleSlamVfxFrames.Length > 0)
            {
                enemy.AttackWindup = 0.55f;
            }

            enemy.OnAttackStarted += HandleEnemyAttackStarted;
            enemy.OnAttacked += HandleEnemyAttacked;

            enemyVisuals[enemy.RuntimeId] = new EnemyVisualHandle
            {
                root = rect,
                bodyImage = body,
                hpFill = fillImg,
                baseColor = body != null ? body.color : Color.white,
                animator = anim,
                lastX = enemy.PositionX,
                formationOffset = offset
            };
        }

        private void HandleBossSpawned(EnemyUnit boss)
        {
            if (bossBarRoot != null) bossBarRoot.SetActive(true);
            if (arenaRect != null)
            {
                JuiceFeedback.SpawnFloatingText(this, GetVfxRoot(), new Vector2(0f, 35f), $"BOSS: {boss.Stats.displayName.ToUpper()}", new Color(1f, 0.4f, 0.3f), 30f, 1.1f);
            }
        }

        private void HandleEnemyDamaged(EnemyUnit enemy, float amount)
        {
            if (!enemyVisuals.TryGetValue(enemy.RuntimeId, out EnemyVisualHandle visual)) return;

            visual.animator?.PlayOneShot(SpriteAnimState.Hurt);

            float flash = juiceConfig != null ? juiceConfig.HitFlashDuration : 0.08f;
            float recoil = juiceConfig != null ? juiceConfig.HitKnockbackDistance * 80f : 14f;
            JuiceFeedback.PlayHitFlashAndRecoil(this, visual.bodyImage, visual.root, visual.baseColor, flash, recoil);

            if (arenaRect != null)
            {
                float popupOffsetY = visual.root.rect.height > 0f ? visual.root.rect.height + 16f : 120f;
                JuiceFeedback.SpawnFloatingText(this, GetVfxRoot(), visual.root.anchoredPosition + new Vector2(0f, popupOffsetY), $"-{Mathf.CeilToInt(amount)}", new Color(1f, 0.88f, 0.35f));
            }
        }

        private void HandleEnemyKilled(EnemyUnit enemy, int gold, int exp)
        {
            enemy.OnDamaged -= HandleEnemyDamaged;
            enemy.OnAttackStarted -= HandleEnemyAttackStarted;
            enemy.OnAttacked -= HandleEnemyAttacked;

            if (enemyVisuals.TryGetValue(enemy.RuntimeId, out EnemyVisualHandle visual))
            {
                enemyVisuals.Remove(enemy.RuntimeId);
                if (visual.root != null)
                {
                    float deathDuration = visual.animator != null
                        ? visual.animator.GetClipDuration(SpriteAnimState.Death)
                        : 0f;

                    if (deathDuration > 0f)
                    {
                        visual.animator.PlayOneShot(SpriteAnimState.Death);
                        if (visual.hpFill != null) visual.hpFill.transform.parent.gameObject.SetActive(false);
                        Destroy(visual.root.gameObject, deathDuration + 0.3f);
                    }
                    else
                    {
                        Destroy(visual.root.gameObject);
                    }
                }
            }

            if (enemy.IsBoss && bossBarRoot != null) bossBarRoot.SetActive(false);
        }

        private void HandleBasicAttack(EnemyUnit target, float damage, int clearedLines)
        {
            if (session == null || session.BasicAttackDelay <= 0f)
            {
                tanukiAnimator?.PlayOneShot(SpriteAnimState.Attack);
            }
        }

        private void HandleSkillTriggered(SkillTriggerInfo info)
        {
            if (arenaRect == null) return;
            if (session == null || session.BasicAttackDelay <= 0f)
            {
                tanukiAnimator?.PlayOneShot(SpriteAnimState.Attack);
            }

            if (info.skillType == SkillType.GooeyBoom && tomatoSplatSprite != null
                && (tomatoProjectileSprite == null || session == null || session.BasicAttackDelay <= 0f))
            {
                SpawnTomatoSplat(GetTargetImpactPos(info.primaryTarget));
            }

            string banner = info.skillType switch
            {
                SkillType.FireClaw => "FIRE CLAW! (BURN)",
                SkillType.GooeyBoom => "GOOEY BOOM! (SLOW)",
                SkillType.Heal => "HEAL!",
                _ => info.skillType.ToString()
            };

            Color color = info.skillType switch
            {
                SkillType.FireClaw => new Color(1f, 0.45f, 0.15f),
                SkillType.GooeyBoom => new Color(0.4f, 0.95f, 0.55f),
                SkillType.Heal => new Color(0.35f, 1f, 0.65f),
                _ => Color.white
            };

            JuiceFeedback.SpawnFloatingText(this, GetVfxRoot(), new Vector2(0f, 68f), banner, color, 28f, 0.9f);
        }

        private void HandleSoulReversalActivated(AlliedShadow shadow)
        {
            if (shadowRect != null)
            {
                shadowRect.gameObject.SetActive(true);
                // Enemy sprites face left; flip horizontally so the summoned ally faces the enemy lane.
                shadowRect.localScale = new Vector3(-1f, 1f, 1f);

                if (shadow.CopiedAnimationSet != null)
                {
                    if (shadowAnimator == null)
                        shadowAnimator = shadowRect.GetComponent<SpriteStateAnimator>()
                                        ?? shadowRect.gameObject.AddComponent<SpriteStateAnimator>();

                    shadowAnimator.Initialize(shadow.CopiedAnimationSet);

                    var img = shadowRect.GetComponent<UnityEngine.UI.Image>();
                    if (img != null)
                    {
                        img.color = new Color(0.55f, 0.35f, 0.85f, 0.75f); // tint ungu transparan
                        img.preserveAspect = true;
                    }
                }
            }

            if (shadowLabel != null)
            {
                if (shadowRect != null && shadowLabel.rectTransform.parent == shadowRect)
                {
                    shadowLabel.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
                }
                shadowLabel.text = $"Shadow\n{shadow.CopiedDisplayName} ({shadow.RemainingAttacks}x)";
            }
            if (arenaRect != null)
            {
                JuiceFeedback.SpawnFloatingText(this, GetVfxRoot(), new Vector2(0f, 82f), "SOUL REVERSAL!", new Color(0.75f, 0.45f, 1f), 32f, 1.0f);
            }
            RefreshUltiVisuals();
        }

        private void HandleShadowAttacked(AlliedShadow shadow, EnemyUnit target, float damage)
        {
            shadowAnimator?.PlayOneShot(SpriteAnimState.Attack);
            if (shadowLabel != null) shadowLabel.text = $"Shadow\n{shadow.CopiedDisplayName} ({shadow.RemainingAttacks}x)";
            RefreshUltiVisuals();
        }

        private void HandleSoulReversalEnded(AlliedShadow shadow)
        {
            if (shadowRect != null) shadowRect.gameObject.SetActive(false);
            RefreshUltiVisuals();
        }

        private void HandleEnemyAttackStarted(EnemyUnit enemy)
        {
            if (!enemyVisuals.TryGetValue(enemy.RuntimeId, out EnemyVisualHandle visual)) return;
            visual.animator?.PlayOneShot(SpriteAnimState.Attack);

            if (enemy.Stats.attackTag == WindSlashTag || enemy.Stats.attackTag == WaterSplashTag)
            {
                StartCoroutine(LaunchProjectileVolleyRoutine(enemy, visual));
            }
            else if (enemy.Stats.attackTag == TentacleSlamTag && arenaRect != null && tanukiRect != null)
            {
                if (visual.attackRoutine != null) StopCoroutine(visual.attackRoutine);
                visual.attackRoutine = StartCoroutine(AnimateTentacleCasterRoutine(enemy, visual));

                if (tentacleSlamVfxFrames != null && tentacleSlamVfxFrames.Length > 0)
                {
                    Vector2 tentaclePos = new Vector2(
                        (-arenaRect.rect.width * 0.5f) + tanukiRect.anchoredPosition.x + (tanukiRect.rect.width * 0.52f),
                        (-arenaRect.rect.height * 0.22f) - 10f);
                    JuiceFeedback.SpawnSpriteBurst(
                        this,
                        GetVfxRoot(),
                        tentaclePos,
                        tentacleSlamVfxFrames,
                        new Vector2(250f, 250f),
                        frameDuration: 0.16f,
                        pivot: new Vector2(0.5f, 0f),
                        pulseScale: false);
                }
            }
        }

        private void HandleEnemyAttacked(EnemyUnit enemy, float damage, string attackTag)
        {
            bool showSlash = enemy.Stats.attackType == AttackType.Melee
                || attackTag == WindSlashTag
                || attackTag == WaterSplashTag
                || attackTag == TentacleSlamTag;
            if (!showSlash || arenaRect == null || tanukiRect == null) return;

            Vector2 hitPos = GetTanukiCenterInArena() + new Vector2(tanukiRect.rect.width * 0.22f, 0f);
            float vfxSize = (attackTag == WindSlashTag || attackTag == TentacleSlamTag) ? 180f : 150f;
            JuiceFeedback.SpawnSpriteBurst(this, GetVfxRoot(), hitPos, meleeHitVfxFrames, new Vector2(vfxSize, vfxSize), frameDuration: 0.15f);
        }

        private System.Collections.IEnumerator LaunchProjectileVolleyRoutine(EnemyUnit enemy, EnemyVisualHandle visual)
        {
            bool isWater = enemy.Stats.attackTag == WaterSplashTag;
            Sprite[] frames = isWater ? waterSplashVfxFrames : windSlashVfxFrames;
            if (frames == null || frames.Length == 0) yield break;

            CombatSession ownerSession = session;
            float windup = enemy.AttackWindup > 0f ? enemy.AttackWindup : 0.9f;
            float launchDelay = windup * (isWater ? 0.36f : 0.45f);
            float elapsed = 0f;
            while (elapsed < launchDelay)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }

            if (session != ownerSession || session == null || !enemy.IsAlive || visual?.root == null || arenaRect == null || tanukiRect == null) yield break;

            Vector2 muzzleOffset = isWater
                ? new Vector2(-visual.root.rect.width * 0.30f, visual.root.rect.height * 0.62f)
                : new Vector2(-visual.root.rect.width * 0.15f, visual.root.rect.height * 0.52f);
            Vector2 startPos = visual.root.anchoredPosition + muzzleOffset;
            Vector2 endPos = GetTanukiCenterInArena() + new Vector2(tanukiRect.rect.width * 0.12f, 0f);
            float flightDuration = Mathf.Clamp(windup * (isWater ? 0.54f : 0.48f), 0.35f, 0.80f);

            JuiceFeedback.SpawnProjectileVolley(
                this,
                GetVfxRoot(),
                startPos,
                endPos,
                frames,
                count: isWater ? 7 : 6,
                duration: flightDuration,
                stagger: isWater ? 0.03f : 0.035f,
                spriteSize: isWater ? new Vector2(42f, 18f) : new Vector2(54f, 54f),
                tint: isWater ? WaterSplashTint : Color.white,
                waveHeight: isWater ? 26f : 28f,
                waveCycles: isWater ? 1f : 2f);
        }

        private System.Collections.IEnumerator AnimateTentacleCasterRoutine(EnemyUnit enemy, EnemyVisualHandle visual)
        {
            float windup = enemy.AttackWindup > 0f ? enemy.AttackWindup : 0.55f;
            float coilEnd = windup * 0.48f;
            const float recoverDur = 0.34f;
            float totalDur = windup + recoverDur;

            Vector2 coilOffset = new Vector2(18f, -20f);
            Vector3 coilScale = new Vector3(1.10f, 0.85f, 1f);
            Vector2 surgeOffset = new Vector2(-34f, 4f);
            Vector3 surgeScale = new Vector3(0.95f, 1.07f, 1f);

            float elapsed = 0f;
            while (elapsed < totalDur && visual.root != null && enemy.IsAlive)
            {
                elapsed += Time.deltaTime;
                Vector2 fromOff, toOff;
                Vector3 fromScale, toScale;
                float fromRot, toRot, phaseT;

                if (elapsed < coilEnd)
                {
                    fromOff = Vector2.zero; toOff = coilOffset;
                    fromScale = Vector3.one; toScale = coilScale;
                    fromRot = 0f; toRot = -6f;
                    phaseT = elapsed / Mathf.Max(0.01f, coilEnd);
                }
                else if (elapsed < windup)
                {
                    fromOff = coilOffset; toOff = surgeOffset;
                    fromScale = coilScale; toScale = surgeScale;
                    fromRot = -6f; toRot = 9f;
                    phaseT = (elapsed - coilEnd) / Mathf.Max(0.01f, windup - coilEnd);
                }
                else
                {
                    fromOff = surgeOffset; toOff = Vector2.zero;
                    fromScale = surgeScale; toScale = Vector3.one;
                    fromRot = 9f; toRot = 0f;
                    phaseT = (elapsed - windup) / recoverDur;
                }

                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(phaseT));
                visual.attackOffset = Vector2.Lerp(fromOff, toOff, t);
                visual.root.localScale = Vector3.Lerp(fromScale, toScale, t);
                visual.root.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(fromRot, toRot, t));
                yield return null;
            }

            if (visual.root != null)
            {
                visual.attackOffset = Vector2.zero;
                visual.root.localScale = Vector3.one;
                visual.root.localRotation = Quaternion.identity;
            }
            visual.attackRoutine = null;
        }

        private Vector2 GetEnemyAnchoredPos(EnemyUnit enemy, EnemyVisualHandle visual)
        {
            Vector2 pos = MapLaneXToArena(enemy.PositionX) + visual.formationOffset + visual.attackOffset;
            if (isSeaStage)
            {
                pos.y += Mathf.Sin((seaBobTime * 2.1f) + (enemy.RuntimeId * 1.4f)) * 4.5f;
            }
            return pos;
        }

        private RectTransform GetVfxRoot()
        {
            if (arenaRect == null) return null;
            if (vfxRoot != null) return vfxRoot;

            GameObject go = new GameObject("RuntimeVfx", typeof(RectTransform));
            vfxRoot = go.GetComponent<RectTransform>();
            vfxRoot.SetParent(arenaRect, false);
            vfxRoot.anchorMin = Vector2.zero;
            vfxRoot.anchorMax = Vector2.one;
            vfxRoot.offsetMin = Vector2.zero;
            vfxRoot.offsetMax = Vector2.zero;
            return vfxRoot;
        }

        private Vector2 GetTanukiCenterInArena()
        {
            return new Vector2(
                (-arenaRect.rect.width * 0.5f) + tanukiRect.anchoredPosition.x,
                (-arenaRect.rect.height * 0.22f) + (tanukiRect.rect.height * 0.5f));
        }

        private Vector2 MapLaneXToArena(float laneX)
        {
            float normalized = Mathf.Clamp01(laneX / spawnX);
            float tanukiRightEdgeX = hasTanukiHomePos
                ? (-arenaRect.rect.width * 0.5f) + tanukiHomeAnchoredPos.x + (tanukiRect.rect.width * 0.5f)
                : -arenaRect.rect.width * 0.35f;
            float leftEdgeX = tanukiRightEdgeX + 12f;
            float rightEdgeX = arenaRect.rect.width * 0.45f;
            float xPos = Mathf.Lerp(leftEdgeX, rightEdgeX, normalized);
            float groundY = -arenaRect.rect.height * 0.22f;
            return new Vector2(xPos, groundY);
        }

        private void ClearEnemyVisuals()
        {
            foreach (KeyValuePair<int, EnemyVisualHandle> pair in enemyVisuals)
            {
                if (pair.Value.root != null) Destroy(pair.Value.root.gameObject);
            }

            enemyVisuals.Clear();
        }

        private void HandleBasicAttackStarted(int clearedLines)
        {
            if (tanukiAnimator != null) tanukiAnimator.PlayOneShot(SpriteAnimState.Attack);
        }

        private void HandleSkillStarted(SkillType type)
        {
            if (tanukiAnimator != null)
            {
                SpriteAnimState anim = type == SkillType.GooeyBoom && tanukiAnimator.GetClipDuration(SpriteAnimState.SkillAttack) > 0f
                    ? SpriteAnimState.SkillAttack
                    : SpriteAnimState.Attack;
                tanukiAnimator.PlayOneShot(anim);
            }

            if (type == SkillType.GooeyBoom && arenaRect != null && tanukiRect != null && tomatoProjectileSprite != null)
            {
                StartCoroutine(LaunchTomatoThrowRoutine(session?.FindFrontEnemy()));
            }
        }

        private System.Collections.IEnumerator LaunchTomatoThrowRoutine(EnemyUnit initialTarget)
        {
            CombatSession ownerSession = session;
            float totalDelay = ownerSession != null && ownerSession.BasicAttackDelay > 0f
                ? ownerSession.BasicAttackDelay
                : 1.2f;

            float clipDuration = tanukiAnimator != null ? tanukiAnimator.GetClipDuration(SpriteAnimState.SkillAttack) : 0f;
            float releaseDelay = clipDuration > 0f ? Mathf.Min(clipDuration, totalDelay * 0.72f) : totalDelay * 0.62f;
            float flightDuration = Mathf.Max(0.20f, totalDelay - releaseDelay);

            Vector2 fallbackEnd = GetTargetImpactPos(initialTarget);
            float elapsed = 0f;
            while (elapsed < releaseDelay)
            {
                if (session != ownerSession || session == null || arenaRect == null || tanukiRect == null) yield break;
                if (initialTarget != null && initialTarget.IsAlive) fallbackEnd = GetTargetImpactPos(initialTarget);
                elapsed += Time.deltaTime;
                yield return null;
            }

            if (session != ownerSession || session == null || arenaRect == null || tanukiRect == null) yield break;

            EnemyUnit target = (initialTarget != null && initialTarget.IsAlive) ? initialTarget : session.FindFrontEnemy();
            Vector2 startPos = GetTanukiCenterInArena() + new Vector2(tanukiRect.rect.width * 0.36f, tanukiRect.rect.height * 0.08f);
            Vector2 endPos = target != null ? GetTargetImpactPos(target) : fallbackEnd;

            JuiceFeedback.SpawnArcProjectile(
                this,
                GetVfxRoot(),
                startPos,
                endPos,
                tomatoProjectileSprite,
                new Vector2(46f, 46f),
                flightDuration,
                arcHeight: 68f,
                spinDegrees: -540f,
                onImpact: () =>
                {
                    if (session != ownerSession || session == null || arenaRect == null) return;
                    EnemyUnit impactTarget = (target != null && target.IsAlive) ? target : session.FindFrontEnemy();
                    SpawnTomatoSplat(impactTarget != null ? GetTargetImpactPos(impactTarget) : endPos);
                });
        }

        private Vector2 GetTargetImpactPos(EnemyUnit target)
        {
            if (target != null && enemyVisuals.TryGetValue(target.RuntimeId, out EnemyVisualHandle visual) && visual.root != null)
            {
                float h = visual.root.rect.height > 0f ? visual.root.rect.height : 120f;
                return visual.root.anchoredPosition + new Vector2(0f, h * 0.45f);
            }

            if (target != null) return MapLaneXToArena(target.PositionX) + new Vector2(0f, 55f);
            return GetTanukiCenterInArena() + new Vector2(220f, 0f);
        }

        private void SpawnTomatoSplat(Vector2 position)
        {
            if (tomatoSplatSprite == null || arenaRect == null) return;
            JuiceFeedback.SpawnSpriteBurst(
                this,
                GetVfxRoot(),
                position,
                new[] { tomatoSplatSprite },
                new Vector2(220f, 220f),
                frameDuration: 0.38f,
                pulseScale: true);
        }

        private void ApplyStageBackground()
        {
            isSeaStage = session != null && session.Stage.StageId >= StageId.Chapter4;
            bool useForest = session != null && !isSeaStage;
            seaBobTime = 0f;

            if (forestParallax != null)
            {
                forestParallax.gameObject.SetActive(useForest);
                if (useForest) forestParallax.ResetScroll();
            }

            if (seaParallax != null)
            {
                seaParallax.gameObject.SetActive(isSeaStage);
                if (isSeaStage) seaParallax.ResetScroll();
            }

            activeParallax = isSeaStage ? seaParallax : (useForest ? forestParallax : null);

            if (tanukiBoatRect != null) tanukiBoatRect.gameObject.SetActive(isSeaStage);
            if (defaultArenaGround != null) defaultArenaGround.SetActive(activeParallax == null);
        }

        private void UpdateLowHpPulse()
        {
            if (!isLowHp)
            {
                return;
            }

            EnsureLowHpVignette();
            if (lowHpVignette == null) return;

            lowHpVignette.enabled = true;

            // Denyut lambat, tetap pakai unscaledTime agar jalan walau hitstop.
            float pulse = 0.5f + (0.5f * Mathf.Sin(Time.unscaledTime * lowHpPulseSpeed));

            // Makin sekarat, makin pekat: HP 30% -> 0% menaikkan alpha dasar.
            float ratio = session.Tanuki.CurrentHp / Mathf.Max(1f, session.Tanuki.MaxHp);
            float danger = 1f - Mathf.Clamp01(ratio / LowHpThreshold);   // 0 di 30%, 1 di 0%
            float maxAlpha = Mathf.Lerp(lowHpMaxAlpha * 0.7f, lowHpMaxAlpha, danger);

            Color c = LowHpVignetteColor;
            c.a = Mathf.Lerp(maxAlpha * 0.25f, maxAlpha, pulse);
            lowHpVignette.color = c;
        }

        private void UpdateLowHpState()
        {
            if (session == null) return;

            float ratio = session.Tanuki.CurrentHp / Mathf.Max(1f, session.Tanuki.MaxHp);
            isLowHp = session.Tanuki.IsAlive && ratio < LowHpThreshold;

            if (!isLowHp && lowHpVignette != null && lowHpVignette.enabled)
            {
                lowHpVignette.enabled = false;
            }
        }

        private void EnsureLowHpVignette()
        {
            if (lowHpVignette != null || arenaRect == null) return;

            // Parent di canvas root agar menutupi seluruh layar, bukan hanya arena.
            Canvas canvas = GetComponentInParent<Canvas>();
            Transform parent = canvas != null ? canvas.rootCanvas.transform : arenaRect;

            GameObject go = new GameObject("LowHpVignette", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            lowHpVignette = go.GetComponent<UnityEngine.UI.Image>();
            lowHpVignette.sprite = lowHpVignetteSprite != null ? lowHpVignetteSprite : CreateVignetteSprite();
            lowHpVignette.raycastTarget = false;
            lowHpVignette.color = new Color(LowHpVignetteColor.r, LowHpVignetteColor.g, LowHpVignetteColor.b, 0f);
            lowHpVignette.enabled = false;
        }

        // Fallback: vignette prosedural (transparan di tengah, merah di tepi).
        private static Sprite CreateVignetteSprite()
        {
            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp
            };

            Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            float maxDist = center.x;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), center) / maxDist;
                    float a = Mathf.Clamp01((d - 0.45f) / 0.55f);
                    a *= a; // tepi lebih pekat, tengah tetap bersih
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        private static void WireButton(UnityEngine.UI.Button button, Action callback)
        {
            if (button == null) return;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => callback?.Invoke());
        }
    }
}
