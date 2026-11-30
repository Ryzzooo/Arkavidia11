using System;
using UnityEngine;
using YokaiBlast.Core;

namespace YokaiBlast.Combat
{
    public sealed class TanukiCombatant : IDamageable
    {
        private float currentHp;
        private float maxHp;
        private float attackPower;
        private float ultiEnergy;
        private float maxUltiEnergy;

        public float CurrentHp => currentHp;
        public float MaxHp => maxHp;
        public float AttackPower => attackPower;
        public float UltiEnergy => ultiEnergy;
        public float MaxUltiEnergy => maxUltiEnergy;
        public bool IsAlive => currentHp > 0f;
        public bool IsUltiReady => ultiEnergy >= maxUltiEnergy && maxUltiEnergy > 0f;
        public StatusEffectContainer StatusEffects { get; } = new StatusEffectContainer();

        public event Action<float, float, float> OnDamaged;
        public event Action<float, float, float> OnHealed;
        public event Action<float, float, bool> OnUltiChanged;
        public event Action OnDied;

        public TanukiCombatant(float maxHp = 100f, float attackPower = 15f, float maxUltiEnergy = 24f)
        {
            this.maxHp = Mathf.Max(1f, maxHp);
            this.attackPower = Mathf.Max(1f, attackPower);
            this.maxUltiEnergy = Mathf.Max(1f, maxUltiEnergy);
            currentHp = this.maxHp;
            ultiEnergy = 0f;
        }

        public void TakeDamage(float amount)
        {
            if (!IsAlive || amount <= 0f) return;

            currentHp = Mathf.Max(0f, currentHp - amount);
            OnDamaged?.Invoke(amount, currentHp, maxHp);

            if (currentHp <= 0f)
            {
                OnDied?.Invoke();
            }
        }

        public float Heal(float amount)
        {
            if (!IsAlive || amount <= 0f) return 0f;

            float previousHp = currentHp;
            currentHp = Mathf.Min(maxHp, currentHp + amount);
            float healed = currentHp - previousHp;

            if (healed > 0f)
            {
                OnHealed?.Invoke(healed, currentHp, maxHp);
            }

            return healed;
        }

        public void AddUltiEnergy(float amount)
        {
            if (!IsAlive || amount <= 0f) return;

            float previous = ultiEnergy;
            ultiEnergy = Mathf.Min(maxUltiEnergy, ultiEnergy + amount);

            if (!Mathf.Approximately(previous, ultiEnergy))
            {
                OnUltiChanged?.Invoke(ultiEnergy, maxUltiEnergy, IsUltiReady);
            }
        }

        public bool TryConsumeUlti()
        {
            if (!IsAlive || !IsUltiReady) return false;

            ultiEnergy = 0f;
            OnUltiChanged?.Invoke(ultiEnergy, maxUltiEnergy, false);
            return true;
        }

        public void Tick(float deltaTime)
        {
            if (!IsAlive) return;
            StatusEffects.Tick(deltaTime, this);
        }
    }
}
