using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using YokaiBlast.Animation;
using YokaiBlast.Combat;

namespace YokaiBlast.UI
{
    /// <summary>
    /// Owns Soul Reversal's copied Yokai silhouette, body animation, signature skill VFX, and exit fade.
    /// </summary>
    public sealed class SoulReversalVfx : MonoBehaviour
    {
        private const string WindSlashTag = "WindSlash";
        private const string WaterSplashTag = "WaterSplash";
        private const string TentacleSlamTag = "TentacleSlam";
        private const string HeadbuttTag = "Headbutt";

        private static readonly Color ShadowTint = new Color(0.68f, 0.50f, 1f, 0.86f);
        private static readonly Color WindSlashTint = new Color(0.90f, 0.80f, 1f, 1f);
        private static readonly Color WaterSplashTint = new Color(0.45f, 0.78f, 1f, 0.95f);
        private static readonly Color TentacleSlamTint = new Color(0.80f, 0.62f, 1f, 0.95f);
        private static readonly Color HitBurstTint = new Color(0.85f, 0.65f, 1f, 1f);

        private CombatSession session;
        private RectTransform arenaRect;
        private RectTransform shadowRect;
        private TMP_Text shadowLabel;
        private Image shadowImage;
        private SpriteStateAnimator shadowAnimator;
        private Func<RectTransform> getVfxRoot;
        private Func<EnemyUnit, Vector2> getEnemyImpactPos;

        private Sprite[] windSlashFrames;
        private Sprite[] waterSplashFrames;
        private Sprite[] tentacleSlamFrames;
        private Sprite[] meleeHitFrames;

        private Vector2 defaultAnchorPos;
        private Vector2 defaultSize;
        private bool hasDefaults;
        private Vector2 activeHomePos;
        private Coroutine bodyAnimRoutine;
        private Coroutine fadeOutRoutine;

        public void Bind(
            CombatSession combatSession,
            RectTransform arena,
            RectTransform shadowTransform,
            TMP_Text label,
            Func<RectTransform> vfxRootProvider,
            Func<EnemyUnit, Vector2> enemyImpactPosProvider,
            Sprite[] windFrames,
            Sprite[] waterFrames,
            Sprite[] tentacleFrames,
            Sprite[] hitFrames)
        {
            Unbind();

            session = combatSession;
            arenaRect = arena;
            shadowRect = shadowTransform;
            shadowLabel = label;
            getVfxRoot = vfxRootProvider;
            getEnemyImpactPos = enemyImpactPosProvider;
            windSlashFrames = windFrames;
            waterSplashFrames = waterFrames;
            tentacleSlamFrames = tentacleFrames;
            meleeHitFrames = hitFrames;

            if (shadowRect != null)
            {
                if (!hasDefaults)
                {
                    defaultAnchorPos = shadowRect.anchoredPosition;
                    defaultSize = shadowRect.sizeDelta;
                    hasDefaults = true;
                }

                shadowImage = shadowRect.GetComponent<Image>();
                shadowRect.gameObject.SetActive(false);
            }

            if (session == null) return;

            session.OnSoulReversalActivated += HandleActivated;
            session.OnShadowAttacked += HandleAttacked;
            session.OnSoulReversalEnded += HandleEnded;
        }

        public void Unbind()
        {
            if (session != null)
            {
                session.OnSoulReversalActivated -= HandleActivated;
                session.OnShadowAttacked -= HandleAttacked;
                session.OnSoulReversalEnded -= HandleEnded;
                session = null;
            }

            StopVisualRoutines();
            if (shadowRect != null) shadowRect.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            Unbind();
        }

        private void HandleActivated(AlliedShadow shadow)
        {
            StopVisualRoutines();

            if (shadowRect != null)
            {
                shadowRect.gameObject.SetActive(true);
                ApplyCopiedForm(shadow);
            }

            UpdateLabel(shadow);

            if (arenaRect != null)
            {
                RectTransform vfxRoot = getVfxRoot?.Invoke();
                JuiceFeedback.SpawnFloatingText(this, vfxRoot, new Vector2(0f, 82f), "SOUL REVERSAL!", new Color(0.75f, 0.45f, 1f), 32f, 1.0f);
            }
        }

        private void HandleAttacked(AlliedShadow shadow, EnemyUnit target, float damage)
        {
            UpdateLabel(shadow);

            string attackTag = shadow.HasCopiedStats ? shadow.CopiedStats.attackTag : string.Empty;

            if (bodyAnimRoutine != null) StopCoroutine(bodyAnimRoutine);
            if (attackTag == TentacleSlamTag)
            {
                bodyAnimRoutine = StartCoroutine(AnimateTentacleCastRoutine());
            }
            else
            {
                shadowAnimator?.PlayOneShot(SpriteAnimState.Attack);
                float lungeDistance = attackTag == HeadbuttTag ? 52f : 20f;
                bodyAnimRoutine = StartCoroutine(AnimateLungeRoutine(lungeDistance, 0.24f));
            }

            SpawnCopiedSkillVfx(attackTag, target);
        }

        private void HandleEnded(AlliedShadow shadow)
        {
            if (shadowRect == null || !shadowRect.gameObject.activeSelf) return;

            if (fadeOutRoutine != null) StopCoroutine(fadeOutRoutine);
            float clipDuration = shadowAnimator != null ? shadowAnimator.GetClipDuration(SpriteAnimState.Attack) : 0f;
            float linger = Mathf.Clamp(clipDuration > 0f ? clipDuration * 0.65f : 0.6f, 0.50f, 0.90f);
            fadeOutRoutine = StartCoroutine(LingerAndFadeOutRoutine(linger, 0.25f));
        }

        private void ApplyCopiedForm(AlliedShadow shadow)
        {
            Vector2 targetSize = defaultSize;
            float targetPosY = 0f;
            Sprite fallbackSprite = null;

            if (shadow.HasCopiedStats && shadow.CopiedStats.unitPrefab != null)
            {
                RectTransform prefabRect = shadow.CopiedStats.unitPrefab.GetComponent<RectTransform>();
                if (prefabRect != null)
                {
                    float avgScale = (shadow.CopiedStats.minSpawnScale + shadow.CopiedStats.maxSpawnScale) * 0.5f;
                    targetSize = prefabRect.sizeDelta * Mathf.Max(0.5f, avgScale);
                    targetPosY = prefabRect.anchoredPosition.y;
                }

                Image prefabImg = shadow.CopiedStats.unitPrefab.GetComponent<Image>();
                if (prefabImg != null) fallbackSprite = prefabImg.sprite;
            }

            shadowRect.pivot = new Vector2(0.5f, 0f);
            shadowRect.sizeDelta = targetSize;
            activeHomePos = new Vector2(defaultAnchorPos.x, targetPosY);
            shadowRect.anchoredPosition = activeHomePos;
            // Enemy sprites natively face left; mirror horizontally so the shadow faces right toward enemies.
            shadowRect.localScale = new Vector3(-1f, 1f, 1f);
            shadowRect.localRotation = Quaternion.identity;

            if (shadowImage == null) shadowImage = shadowRect.GetComponent<Image>();
            if (shadowImage != null)
            {
                shadowImage.color = ShadowTint;
                shadowImage.preserveAspect = true;
                shadowImage.raycastTarget = false;
                if (fallbackSprite != null) shadowImage.sprite = fallbackSprite;
            }

            if (shadow.CopiedAnimationSet != null)
            {
                if (shadowAnimator == null)
                {
                    shadowAnimator = shadowRect.GetComponent<SpriteStateAnimator>()
                        ?? shadowRect.gameObject.AddComponent<SpriteStateAnimator>();
                }
                shadowAnimator.Initialize(shadow.CopiedAnimationSet);
            }

            if (shadowLabel != null && shadowLabel.rectTransform.parent == shadowRect)
            {
                RectTransform labelRt = shadowLabel.rectTransform;
                labelRt.anchorMin = new Vector2(0.5f, 1f);
                labelRt.anchorMax = new Vector2(0.5f, 1f);
                labelRt.pivot = new Vector2(0.5f, 0f);
                labelRt.anchoredPosition = new Vector2(0f, 6f);
                labelRt.localScale = new Vector3(-1f, 1f, 1f);
            }
        }

        private void SpawnCopiedSkillVfx(string attackTag, EnemyUnit target)
        {
            RectTransform vfxRoot = getVfxRoot?.Invoke();
            if (vfxRoot == null || arenaRect == null || shadowRect == null) return;

            Vector2 enemyImpactPos = getEnemyImpactPos != null ? getEnemyImpactPos(target) : Vector2.zero;
            Vector2 shadowBaseInVfx = GetShadowBaseInVfx();

            if (attackTag == WindSlashTag && windSlashFrames != null && windSlashFrames.Length > 0)
            {
                Vector2 muzzle = shadowBaseInVfx + new Vector2(shadowRect.rect.width * 0.15f, shadowRect.rect.height * 0.52f);
                JuiceFeedback.SpawnProjectileVolley(
                    this,
                    vfxRoot,
                    muzzle,
                    enemyImpactPos,
                    windSlashFrames,
                    count: 6,
                    duration: 0.42f,
                    stagger: 0.03f,
                    spriteSize: new Vector2(54f, 54f),
                    tint: WindSlashTint,
                    waveHeight: 28f,
                    waveCycles: 2f,
                    flipX: true);
                SpawnHitBurst(vfxRoot, enemyImpactPos, 180f);
                return;
            }

            if (attackTag == WaterSplashTag && waterSplashFrames != null && waterSplashFrames.Length > 0)
            {
                Vector2 muzzle = shadowBaseInVfx + new Vector2(shadowRect.rect.width * 0.30f, shadowRect.rect.height * 0.62f);
                JuiceFeedback.SpawnProjectileVolley(
                    this,
                    vfxRoot,
                    muzzle,
                    enemyImpactPos,
                    waterSplashFrames,
                    count: 7,
                    duration: 0.42f,
                    stagger: 0.025f,
                    spriteSize: new Vector2(42f, 18f),
                    tint: WaterSplashTint,
                    waveHeight: 26f,
                    waveCycles: 1f,
                    flipX: true);
                SpawnHitBurst(vfxRoot, enemyImpactPos, 150f);
                return;
            }

            if (attackTag == TentacleSlamTag && tentacleSlamFrames != null && tentacleSlamFrames.Length > 0)
            {
                Vector2 groundHitPos = new Vector2(enemyImpactPos.x, (-arenaRect.rect.height * 0.22f) - 10f);
                JuiceFeedback.SpawnSpriteBurst(
                    this,
                    vfxRoot,
                    groundHitPos,
                    tentacleSlamFrames,
                    new Vector2(250f, 250f),
                    frameDuration: 0.14f,
                    pivot: new Vector2(0.5f, 0f),
                    pulseScale: false,
                    tint: TentacleSlamTint,
                    flipX: true);
                SpawnHitBurst(vfxRoot, enemyImpactPos, 180f);
                return;
            }

            SpawnHitBurst(vfxRoot, enemyImpactPos, 150f);
        }

        private void SpawnHitBurst(RectTransform vfxRoot, Vector2 pos, float size)
        {
            if (meleeHitFrames == null || meleeHitFrames.Length == 0) return;
            JuiceFeedback.SpawnSpriteBurst(
                this,
                vfxRoot,
                pos,
                meleeHitFrames,
                new Vector2(size, size),
                frameDuration: 0.15f,
                tint: HitBurstTint,
                flipX: true);
        }

        private Vector2 GetShadowBaseInVfx()
        {
            return new Vector2(
                (-arenaRect.rect.width * 0.5f) + shadowRect.anchoredPosition.x,
                (-arenaRect.rect.height * 0.22f) + shadowRect.anchoredPosition.y);
        }

        private IEnumerator AnimateLungeRoutine(float distanceX, float duration)
        {
            if (shadowRect == null) yield break;

            float half = Mathf.Max(0.04f, duration * 0.5f);
            Vector2 peakPos = activeHomePos + new Vector2(distanceX, 0f);
            float elapsed = 0f;
            while (elapsed < half && shadowRect != null)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / half);
                shadowRect.anchoredPosition = Vector2.Lerp(activeHomePos, peakPos, 1f - ((1f - t) * (1f - t)));
                yield return null;
            }

            elapsed = 0f;
            while (elapsed < half && shadowRect != null)
            {
                elapsed += Time.deltaTime;
                shadowRect.anchoredPosition = Vector2.Lerp(peakPos, activeHomePos, Mathf.Clamp01(elapsed / half));
                yield return null;
            }

            if (shadowRect != null) shadowRect.anchoredPosition = activeHomePos;
            bodyAnimRoutine = null;
        }

        private IEnumerator AnimateTentacleCastRoutine()
        {
            if (shadowRect == null) yield break;

            const float coilDur = 0.16f;
            const float surgeDur = 0.20f;
            const float recoverDur = 0.26f;
            float totalDur = coilDur + surgeDur + recoverDur;

            Vector2 coilOffset = new Vector2(-18f, -20f);
            Vector3 coilScale = new Vector3(-1.10f, 0.85f, 1f);
            Vector2 surgeOffset = new Vector2(34f, 4f);
            Vector3 surgeScale = new Vector3(-0.95f, 1.07f, 1f);
            Vector3 restScale = new Vector3(-1f, 1f, 1f);

            float elapsed = 0f;
            while (elapsed < totalDur && shadowRect != null)
            {
                elapsed += Time.deltaTime;
                Vector2 fromOff, toOff;
                Vector3 fromScale, toScale;
                float fromRot, toRot, phaseT;

                if (elapsed < coilDur)
                {
                    fromOff = Vector2.zero; toOff = coilOffset;
                    fromScale = restScale; toScale = coilScale;
                    fromRot = 0f; toRot = 6f;
                    phaseT = elapsed / coilDur;
                }
                else if (elapsed < coilDur + surgeDur)
                {
                    fromOff = coilOffset; toOff = surgeOffset;
                    fromScale = coilScale; toScale = surgeScale;
                    fromRot = 6f; toRot = -5f;
                    phaseT = (elapsed - coilDur) / surgeDur;
                }
                else
                {
                    fromOff = surgeOffset; toOff = Vector2.zero;
                    fromScale = surgeScale; toScale = restScale;
                    fromRot = -5f; toRot = 0f;
                    phaseT = (elapsed - coilDur - surgeDur) / recoverDur;
                }

                float eased = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(phaseT));
                shadowRect.anchoredPosition = activeHomePos + Vector2.Lerp(fromOff, toOff, eased);
                shadowRect.localScale = Vector3.Lerp(fromScale, toScale, eased);
                shadowRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(fromRot, toRot, eased));
                yield return null;
            }

            if (shadowRect != null)
            {
                shadowRect.anchoredPosition = activeHomePos;
                shadowRect.localScale = restScale;
                shadowRect.localRotation = Quaternion.identity;
            }
            bodyAnimRoutine = null;
        }

        private IEnumerator LingerAndFadeOutRoutine(float lingerDuration, float fadeDuration)
        {
            float elapsed = 0f;
            while (elapsed < lingerDuration && shadowRect != null)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }

            elapsed = 0f;
            Color startColor = shadowImage != null ? shadowImage.color : ShadowTint;
            while (elapsed < fadeDuration && shadowRect != null)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / Mathf.Max(0.05f, fadeDuration));
                if (shadowImage != null)
                {
                    shadowImage.color = new Color(startColor.r, startColor.g, startColor.b, startColor.a * (1f - t));
                }
                yield return null;
            }

            if (shadowRect != null) shadowRect.gameObject.SetActive(false);
            fadeOutRoutine = null;
        }

        private void UpdateLabel(AlliedShadow shadow)
        {
            if (shadowLabel == null) return;
            shadowLabel.text = $"Shadow {shadow.CopiedDisplayName} ({shadow.RemainingAttacks}x)";
        }

        private void StopVisualRoutines()
        {
            if (bodyAnimRoutine != null)
            {
                StopCoroutine(bodyAnimRoutine);
                bodyAnimRoutine = null;
            }

            if (fadeOutRoutine != null)
            {
                StopCoroutine(fadeOutRoutine);
                fadeOutRoutine = null;
            }
        }
    }
}
