using System;
using System.Collections;
using UnityEngine;
using YokaiBlast.Animation;
using YokaiBlast.Combat;
using YokaiBlast.Core;

namespace YokaiBlast.UI
{
    /// <summary>
    /// Owns Tanuki's attack/skill animation triggers and VFX (Basic Slash, FireClaw Red Slash, GooeyBoom Tomato, Heal Plus).
    /// </summary>
    public sealed class TanukiCombatVfx : MonoBehaviour
    {
        private static readonly Vector2[] HealOffsets =
        {
            new Vector2(-28f, -6f),
            new Vector2(26f, 8f),
            new Vector2(0f, 24f)
        };

        [Header("Basic Attack & Fire Claw")]
        [SerializeField] private Sprite slashEffectSprite;
        [SerializeField, Min(16f)] private float slashSize = 180f;
        [SerializeField] private Color fireClawSlashColor = new Color(1f, 0.22f, 0.14f, 1f);

        [Header("Gooey Boom (Tomato Throw)")]
        [SerializeField] private Sprite tomatoProjectileSprite;
        [SerializeField] private Sprite tomatoSplatSprite;
        [SerializeField, Min(16f)] private float tomatoProjectileSize = 52f;
        [SerializeField, Min(32f)] private float tomatoSplatSize = 220f;

        [Header("Heal")]
        [SerializeField] private Sprite healPlusSprite;
        [SerializeField, Min(12f)] private float healPlusSize = 44f;

        private CombatSession session;
        private SpriteStateAnimator tanukiAnimator;
        private RectTransform tanukiRect;
        private Func<RectTransform> getVfxRoot;
        private Func<Vector2> getTanukiCenter;
        private Func<EnemyUnit, Vector2> getEnemyImpactPos;

        public void Bind(
            CombatSession combatSession,
            SpriteStateAnimator animator,
            RectTransform tanukiTransform,
            Func<RectTransform> vfxRootProvider,
            Func<Vector2> tanukiCenterProvider,
            Func<EnemyUnit, Vector2> enemyImpactPosProvider)
        {
            Unbind();

            session = combatSession;
            tanukiAnimator = animator;
            tanukiRect = tanukiTransform;
            getVfxRoot = vfxRootProvider;
            getTanukiCenter = tanukiCenterProvider;
            getEnemyImpactPos = enemyImpactPosProvider;

            if (session == null) return;

            session.OnBasicAttackStarted += HandleBasicAttackStarted;
            session.OnBasicAttackExecuted += HandleBasicAttackExecuted;
            session.OnSkillStarted += HandleSkillStarted;
            session.OnSkillTriggered += HandleSkillTriggered;
        }

        public void Unbind()
        {
            if (session != null)
            {
                session.OnBasicAttackStarted -= HandleBasicAttackStarted;
                session.OnBasicAttackExecuted -= HandleBasicAttackExecuted;
                session.OnSkillStarted -= HandleSkillStarted;
                session.OnSkillTriggered -= HandleSkillTriggered;
                session = null;
            }

            if (this != null) StopAllCoroutines();
        }

        private void OnDestroy()
        {
            Unbind();
        }

        private void HandleBasicAttackStarted(int clearedLines)
        {
            tanukiAnimator?.PlayOneShot(SpriteAnimState.Attack);
        }

        private void HandleBasicAttackExecuted(EnemyUnit target, float damage, int clearedLines)
        {
            if (session == null || session.BasicAttackDelay <= 0f)
            {
                tanukiAnimator?.PlayOneShot(SpriteAnimState.Attack);
            }

            SpawnSlash(target, Color.white, 1f, flipX: false);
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

            if (type == SkillType.GooeyBoom && tomatoProjectileSprite != null && tanukiRect != null)
            {
                StartCoroutine(LaunchTomatoThrowRoutine(session?.FindFrontEnemy()));
            }
        }

        private void HandleSkillTriggered(SkillTriggerInfo info)
        {
            if (session == null || session.BasicAttackDelay <= 0f)
            {
                tanukiAnimator?.PlayOneShot(SpriteAnimState.Attack);
            }

            switch (info.skillType)
            {
                case SkillType.FireClaw:
                    SpawnSlash(info.primaryTarget, fireClawSlashColor, 1.2f, flipX: true);
                    break;
                case SkillType.GooeyBoom:
                    if (tomatoProjectileSprite == null || session == null || session.BasicAttackDelay <= 0f)
                    {
                        SpawnTomatoSplat(ResolveEnemyImpactPos(info.primaryTarget));
                    }
                    break;
                case SkillType.Heal:
                    SpawnHealEffect();
                    break;
            }
        }

        private IEnumerator LaunchTomatoThrowRoutine(EnemyUnit initialTarget)
        {
            CombatSession ownerSession = session;
            float totalDelay = ownerSession != null && ownerSession.BasicAttackDelay > 0f
                ? ownerSession.BasicAttackDelay
                : 1.2f;

            float clipDuration = tanukiAnimator != null ? tanukiAnimator.GetClipDuration(SpriteAnimState.SkillAttack) : 0f;
            float releaseDelay = clipDuration > 0f ? Mathf.Min(clipDuration, totalDelay * 0.72f) : totalDelay * 0.62f;
            float flightDuration = Mathf.Max(0.20f, totalDelay - releaseDelay);

            Vector2 fallbackEnd = ResolveEnemyImpactPos(initialTarget);
            float elapsed = 0f;
            while (elapsed < releaseDelay)
            {
                if (session != ownerSession || session == null || tanukiRect == null) yield break;
                if (initialTarget != null && initialTarget.IsAlive) fallbackEnd = ResolveEnemyImpactPos(initialTarget);
                elapsed += Time.deltaTime;
                yield return null;
            }

            RectTransform vfxRoot = getVfxRoot?.Invoke();
            if (session != ownerSession || session == null || tanukiRect == null || vfxRoot == null) yield break;

            EnemyUnit target = (initialTarget != null && initialTarget.IsAlive) ? initialTarget : session.FindFrontEnemy();
            Vector2 tanukiCenter = getTanukiCenter != null ? getTanukiCenter() : Vector2.zero;
            Vector2 startPos = tanukiCenter + new Vector2(tanukiRect.rect.width * 0.36f, tanukiRect.rect.height * 0.08f);
            Vector2 endPos = target != null ? ResolveEnemyImpactPos(target) : fallbackEnd;

            JuiceFeedback.SpawnArcProjectile(
                this,
                vfxRoot,
                startPos,
                endPos,
                tomatoProjectileSprite,
                new Vector2(tomatoProjectileSize, tomatoProjectileSize),
                flightDuration,
                arcHeight: 68f,
                spinDegrees: -540f,
                onImpact: () =>
                {
                    if (session != ownerSession || session == null) return;
                    EnemyUnit impactTarget = (target != null && target.IsAlive) ? target : session.FindFrontEnemy();
                    SpawnTomatoSplat(impactTarget != null ? ResolveEnemyImpactPos(impactTarget) : endPos);
                });
        }

        private void SpawnSlash(EnemyUnit target, Color tint, float scale, bool flipX)
        {
            RectTransform vfxRoot = getVfxRoot?.Invoke();
            if (slashEffectSprite == null || vfxRoot == null || target == null) return;

            float size = slashSize * scale;
            JuiceFeedback.SpawnSpriteBurst(
                this,
                vfxRoot,
                ResolveEnemyImpactPos(target),
                new[] { slashEffectSprite },
                new Vector2(size, size),
                frameDuration: 0.24f,
                pulseScale: true,
                tint: tint,
                flipX: flipX);
        }

        private void SpawnTomatoSplat(Vector2 position)
        {
            RectTransform vfxRoot = getVfxRoot?.Invoke();
            if (tomatoSplatSprite == null || vfxRoot == null) return;

            JuiceFeedback.SpawnSpriteBurst(
                this,
                vfxRoot,
                position,
                new[] { tomatoSplatSprite },
                new Vector2(tomatoSplatSize, tomatoSplatSize),
                frameDuration: 0.40f,
                pulseScale: true);
        }

        private void SpawnHealEffect()
        {
            RectTransform vfxRoot = getVfxRoot?.Invoke();
            if (healPlusSprite == null || vfxRoot == null || getTanukiCenter == null) return;

            Vector2 center = getTanukiCenter();
            for (int i = 0; i < HealOffsets.Length; i++)
            {
                float size = healPlusSize * (i == 2 ? 1.15f : 0.9f);
                JuiceFeedback.SpawnRisingSprite(
                    this,
                    vfxRoot,
                    center + HealOffsets[i],
                    healPlusSprite,
                    new Vector2(size, size),
                    risePixels: 64f,
                    duration: 0.65f,
                    delay: i * 0.08f);
            }
        }

        private Vector2 ResolveEnemyImpactPos(EnemyUnit target)
        {
            if (getEnemyImpactPos != null) return getEnemyImpactPos(target);
            return Vector2.zero;
        }
    }
}
