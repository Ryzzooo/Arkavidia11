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
        private static readonly Color TanukiHitFlashColor = new Color(1f, 0.28f, 0.28f, 1f);
        private static readonly Color WaterSplashTint = new Color(0.75f, 0.96f, 1f, 1f);
        private static readonly Vector2[] SquadFormationOffsets =
        {
            Vector2.zero,
            new Vector2(64f, 8f),
            new Vector2(128f, 2f),
            new Vector2(32f, -6f)
        };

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

        public event Action OnSoulReversalRequested;
        public event Action OnRetryRequested;
        public event Action OnNextStageRequested;
        public event Action OnReturnToMenuRequested;
        public event Action OnPauseRequested;
        public event Action OnResumeRequested;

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
                waveStatusLabel.text = $"{session.Stage.StageName} | Next: {nextTarget} ({transitionSecond}s)";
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
            if (ultiGaugeFill != null) ultiGaugeFill.fillAmount = Mathf.Clamp01(current / Mathf.Max(1f, max));
            if (ultiGaugeLabel != null) ultiGaugeLabel.text = isReady ? "SOUL REVERSAL READY!" : $"ULTI {Mathf.FloorToInt(current)}/{Mathf.FloorToInt(max)}";
            if (soulReversalButton != null) soulReversalButton.interactable = isReady;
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
            if (tanukiAnimator != null) tanukiAnimator.PlayOneShot(SpriteAnimState.Attack);
        }

        private void HandleSkillTriggered(SkillTriggerInfo info)
        {
            if (arenaRect == null) return;
            if (tanukiAnimator != null) tanukiAnimator.PlayOneShot(SpriteAnimState.Attack);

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

            if (shadowLabel != null) shadowLabel.text = $"Shadow\n{shadow.CopiedDisplayName} ({shadow.RemainingAttacks}x)";
            if (arenaRect != null)
            {
                JuiceFeedback.SpawnFloatingText(this, GetVfxRoot(), new Vector2(0f, 82f), "SOUL REVERSAL!", new Color(0.75f, 0.45f, 1f), 32f, 1.0f);
            }
        }

        private void HandleShadowAttacked(AlliedShadow shadow, EnemyUnit target, float damage)
        {
            shadowAnimator?.PlayOneShot(SpriteAnimState.Attack);
            if (shadowLabel != null) shadowLabel.text = $"Shadow\n{shadow.CopiedDisplayName} ({shadow.RemainingAttacks}x)";
        }

        private void HandleSoulReversalEnded(AlliedShadow shadow)
        {
            if (shadowRect != null) shadowRect.gameObject.SetActive(false);
        }

        private void HandleEnemyAttackStarted(EnemyUnit enemy)
        {
            if (!enemyVisuals.TryGetValue(enemy.RuntimeId, out EnemyVisualHandle visual)) return;
            visual.animator?.PlayOneShot(SpriteAnimState.Attack);

            if (enemy.Stats.attackTag == WindSlashTag || enemy.Stats.attackTag == WaterSplashTag)
            {
                StartCoroutine(LaunchProjectileVolleyRoutine(enemy, visual));
            }
        }

        private void HandleEnemyAttacked(EnemyUnit enemy, float damage, string attackTag)
        {
            bool showSlash = enemy.Stats.attackType == AttackType.Melee || attackTag == WindSlashTag || attackTag == WaterSplashTag;
            if (!showSlash || arenaRect == null || tanukiRect == null) return;

            Vector2 hitPos = GetTanukiCenterInArena() + new Vector2(tanukiRect.rect.width * 0.22f, 0f);
            float vfxSize = attackTag == WindSlashTag ? 175f : 150f;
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

        private Vector2 GetEnemyAnchoredPos(EnemyUnit enemy, EnemyVisualHandle visual)
        {
            Vector2 pos = MapLaneXToArena(enemy.PositionX) + visual.formationOffset;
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
            if (tanukiAnimator != null) tanukiAnimator.PlayOneShot(SpriteAnimState.Attack);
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

        private static void WireButton(UnityEngine.UI.Button button, Action callback)
        {
            if (button == null) return;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => callback?.Invoke());
        }
    }
}
