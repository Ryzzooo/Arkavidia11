using System;
using UnityEngine;
using YokaiBlast.Animation;

namespace YokaiBlast.Combat
{
    public sealed class AlliedShadow
    {
        private readonly string copiedEnemyId;
        private readonly string copiedDisplayName;
        private readonly float attackDamage;
        private readonly float attackInterval;

        private int remainingAttacks;
        private float attackTimer;

        public string CopiedEnemyId => copiedEnemyId;
        public string CopiedDisplayName => copiedDisplayName;
        public float AttackDamage => attackDamage;
        public int RemainingAttacks => remainingAttacks;
        public bool IsActive => remainingAttacks > 0;

        public SpriteAnimationSetSO CopiedAnimationSet { get; }
        public EnemyStats CopiedStats { get; }
        public bool HasCopiedStats { get; }

        public event Action<AlliedShadow, EnemyUnit, float> OnAttackExecuted;
        public event Action<AlliedShadow> OnExpired;

        public AlliedShadow(
            string copiedEnemyId,
            string copiedDisplayName,
            float attackDamage,
            int attackCount = 3,
            float attackInterval = 0.4f,
            SpriteAnimationSetSO animationSet = null,
            EnemyStats? copiedStats = null)
        {
            this.copiedEnemyId = copiedEnemyId;
            this.copiedDisplayName = copiedDisplayName;
            this.attackDamage = Mathf.Max(1f, attackDamage);
            remainingAttacks = Mathf.Max(1, attackCount);
            this.attackInterval = Mathf.Max(0.05f, attackInterval);
            // Fire the first shadow strike right away so Soul Reversal feels responsive.
            attackTimer = this.attackInterval;
            CopiedAnimationSet = animationSet;
            HasCopiedStats = copiedStats.HasValue;
            CopiedStats = copiedStats ?? default;
        }

        public bool Tick(float deltaTime, EnemyUnit target)
        {
            if (!IsActive || target == null || !target.IsAlive) return false;

            attackTimer += Mathf.Max(0f, deltaTime);
            if (attackTimer < attackInterval) return false;

            attackTimer -= attackInterval;
            remainingAttacks--;
            target.TakeDamage(attackDamage);
            OnAttackExecuted?.Invoke(this, target, attackDamage);

            if (remainingAttacks <= 0)
            {
                OnExpired?.Invoke(this);
            }

            return true;
        }
    }
}
