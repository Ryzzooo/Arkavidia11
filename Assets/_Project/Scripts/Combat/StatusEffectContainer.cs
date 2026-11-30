using System;
using System.Collections.Generic;
using UnityEngine;
using YokaiBlast.Core;

namespace YokaiBlast.Combat
{
    public sealed class StatusEffectContainer
    {
        private struct ActiveStatus
        {
            public StatusEffectType type;
            public float remainingDuration;
            public float magnitude;
            public float tickInterval;
            public float tickTimer;
        }

        private readonly List<ActiveStatus> activeEffects = new List<ActiveStatus>(2);

        public event Action<StatusEffectType> OnStatusApplied;
        public event Action<StatusEffectType> OnStatusExpired;
        public event Action<StatusEffectType, float> OnStatusTicked;

        public void ApplyBurn(float damagePerTick, float tickInterval, float duration)
        {
            if (damagePerTick <= 0f || duration <= 0f) return;
            ApplyOrRefresh(StatusEffectType.Burn, damagePerTick, Mathf.Max(0.1f, tickInterval), duration);
        }

        public void ApplySlow(float slowPercent, float duration)
        {
            float clampedSlow = Mathf.Clamp(slowPercent, 0f, 0.85f);
            if (clampedSlow <= 0f || duration <= 0f) return;
            ApplyOrRefresh(StatusEffectType.Slow, clampedSlow, 0f, duration);
        }

        public bool HasEffect(StatusEffectType type)
        {
            for (int i = 0; i < activeEffects.Count; i++)
            {
                if (activeEffects[i].type == type) return true;
            }

            return false;
        }

        public float GetMoveSpeedMultiplier()
        {
            for (int i = 0; i < activeEffects.Count; i++)
            {
                if (activeEffects[i].type == StatusEffectType.Slow)
                {
                    return 1f - activeEffects[i].magnitude;
                }
            }

            return 1f;
        }

        public void Tick(float deltaTime, IDamageable owner)
        {
            if (deltaTime <= 0f || activeEffects.Count == 0) return;

            for (int i = activeEffects.Count - 1; i >= 0; i--)
            {
                ActiveStatus effect = activeEffects[i];
                effect.remainingDuration -= deltaTime;

                if (effect.type == StatusEffectType.Burn && owner != null && owner.IsAlive)
                {
                    effect.tickTimer += deltaTime;
                    while (effect.tickTimer >= effect.tickInterval && owner.IsAlive)
                    {
                        effect.tickTimer -= effect.tickInterval;
                        owner.TakeDamage(effect.magnitude);
                        OnStatusTicked?.Invoke(StatusEffectType.Burn, effect.magnitude);
                    }
                }

                if (effect.remainingDuration <= 0f)
                {
                    activeEffects.RemoveAt(i);
                    OnStatusExpired?.Invoke(effect.type);
                }
                else
                {
                    activeEffects[i] = effect;
                }
            }
        }

        public void Clear()
        {
            activeEffects.Clear();
        }

        private void ApplyOrRefresh(StatusEffectType type, float magnitude, float tickInterval, float duration)
        {
            for (int i = 0; i < activeEffects.Count; i++)
            {
                if (activeEffects[i].type != type) continue;

                ActiveStatus existing = activeEffects[i];
                existing.remainingDuration = Mathf.Max(existing.remainingDuration, duration);
                existing.magnitude = Mathf.Max(existing.magnitude, magnitude);
                if (tickInterval > 0f) existing.tickInterval = tickInterval;
                activeEffects[i] = existing;
                OnStatusApplied?.Invoke(type);
                return;
            }

            activeEffects.Add(new ActiveStatus
            {
                type = type,
                remainingDuration = duration,
                magnitude = magnitude,
                tickInterval = tickInterval,
                tickTimer = 0f
            });
            OnStatusApplied?.Invoke(type);
        }
    }
}
