using System;
using UnityEngine;
using YokaiBlast.Core;

namespace YokaiBlast.Combat
{
    public sealed class EnemyUnit : IDamageable
    {
        private readonly EnemyStats stats;
        private float currentHp;
        private float positionX;
        private float attackTimer;
        private bool isWindingUp;
        private float windupTimer;

        public int RuntimeId { get; }
        public float AttackWindup { get; set; }
        public EnemyStats Stats => stats;
        public float CurrentHp => currentHp;
        public float MaxHp => stats.maxHp;
        public float PositionX => positionX;
        public bool IsAlive => currentHp > 0f;
        public bool IsBoss => stats.isBoss;
        public StatusEffectContainer StatusEffects { get; } = new StatusEffectContainer();

        public event Action<EnemyUnit, float> OnDamaged;
        public event Action<EnemyUnit, float, string> OnAttacked;
        public event Action<EnemyUnit> OnDied;
        public event Action<EnemyUnit> OnAttackStarted;

        public EnemyUnit(int runtimeId, EnemyStats stats, float spawnX)
        {
            RuntimeId = runtimeId;
            this.stats = stats;
            currentHp = stats.maxHp;
            positionX = spawnX;
            attackTimer = 0f;
        }

        public void TakeDamage(float amount)
        {
            if (!IsAlive || amount <= 0f) return;

            currentHp = Mathf.Max(0f, currentHp - amount);
            OnDamaged?.Invoke(this, amount);

            if (currentHp <= 0f)
            {
                OnDied?.Invoke(this);
            }
        }

        public void Tick(float deltaTime, float targetX, IDamageable target)
        {
            if (!IsAlive || deltaTime <= 0f) return;

            StatusEffects.Tick(deltaTime, this);
            if (!IsAlive) return;

            float stopX = targetX + stats.attackRange;
            if (positionX > stopX)
            {
                float speed = stats.moveSpeed * StatusEffects.GetMoveSpeedMultiplier();
                positionX = Mathf.Max(stopX, positionX - (speed * deltaTime));
                return;
            }

            if (target == null || !target.IsAlive)
            {
                isWindingUp = false;
                return;
            }

            if (isWindingUp)
            {
                windupTimer -= deltaTime;
                if (windupTimer <= 0f)
                {
                    isWindingUp = false;
                    ResolveAttack(target);
                }
                return;
            }

            attackTimer += deltaTime;
            if (attackTimer >= stats.attackCooldown)
            {
                attackTimer -= stats.attackCooldown;

                if (AttackWindup <= 0f)
                {
                    ResolveAttack(target);
                }
                else
                {
                    isWindingUp = true;
                    windupTimer = AttackWindup;
                    OnAttackStarted?.Invoke(this);
                }
            }
        }

        private void ResolveAttack(IDamageable target)
        {
            target.TakeDamage(stats.attackDamage);
            OnAttacked?.Invoke(this, stats.attackDamage, stats.attackTag);
        }
    }
}
