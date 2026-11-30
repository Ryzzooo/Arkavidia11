using UnityEngine;

namespace YokaiBlast.Combat
{
    public readonly struct SkillSettings
    {
        public readonly float fireClawDamageMultiplier;
        public readonly float fireClawDamagePerLevel;
        public readonly float burnDamagePerTick;
        public readonly float burnTickInterval;
        public readonly float burnDuration;

        public readonly float gooeyBoomDamageMultiplier;
        public readonly float gooeyBoomDamagePerLevel;
        public readonly float gooeyBoomAoeRadius;
        public readonly float slowPercent;
        public readonly float slowDuration;

        public readonly float healBaseAmount;
        public readonly float healPerLevel;

        public readonly float soulReversalDamageMultiplier;
        public readonly float soulReversalPerLevel;
        public readonly int soulReversalAttackCount;
        public readonly float soulReversalAttackInterval;

        public static SkillSettings Default => new SkillSettings(
            1.6f, 0.25f, 5f, 1.0f, 3.0f,
            1.2f, 0.20f, 2.5f, 0.45f, 3.5f,
            25f, 8f,
            1.75f, 0.30f, 3, 0.4f);

        public SkillSettings(
            float fireClawDamageMultiplier,
            float fireClawDamagePerLevel,
            float burnDamagePerTick,
            float burnTickInterval,
            float burnDuration,
            float gooeyBoomDamageMultiplier,
            float gooeyBoomDamagePerLevel,
            float gooeyBoomAoeRadius,
            float slowPercent,
            float slowDuration,
            float healBaseAmount,
            float healPerLevel,
            float soulReversalDamageMultiplier,
            float soulReversalPerLevel,
            int soulReversalAttackCount,
            float soulReversalAttackInterval)
        {
            this.fireClawDamageMultiplier = Mathf.Max(0.1f, fireClawDamageMultiplier);
            this.fireClawDamagePerLevel = Mathf.Max(0f, fireClawDamagePerLevel);
            this.burnDamagePerTick = Mathf.Max(0.5f, burnDamagePerTick);
            this.burnTickInterval = Mathf.Max(0.1f, burnTickInterval);
            this.burnDuration = Mathf.Max(0.2f, burnDuration);

            this.gooeyBoomDamageMultiplier = Mathf.Max(0.1f, gooeyBoomDamageMultiplier);
            this.gooeyBoomDamagePerLevel = Mathf.Max(0f, gooeyBoomDamagePerLevel);
            this.gooeyBoomAoeRadius = Mathf.Max(0.5f, gooeyBoomAoeRadius);
            this.slowPercent = Mathf.Clamp(slowPercent, 0.05f, 0.85f);
            this.slowDuration = Mathf.Max(0.2f, slowDuration);

            this.healBaseAmount = Mathf.Max(1f, healBaseAmount);
            this.healPerLevel = Mathf.Max(0f, healPerLevel);

            this.soulReversalDamageMultiplier = Mathf.Max(1f, soulReversalDamageMultiplier);
            this.soulReversalPerLevel = Mathf.Max(0f, soulReversalPerLevel);
            this.soulReversalAttackCount = Mathf.Max(1, soulReversalAttackCount);
            this.soulReversalAttackInterval = Mathf.Max(0.05f, soulReversalAttackInterval);
        }

        public float GetFireClawMultiplier(int level) => fireClawDamageMultiplier + (Mathf.Max(0, level - 1) * fireClawDamagePerLevel);
        public float GetGooeyBoomMultiplier(int level) => gooeyBoomDamageMultiplier + (Mathf.Max(0, level - 1) * gooeyBoomDamagePerLevel);
        public float GetHealAmount(int level) => healBaseAmount + (Mathf.Max(0, level - 1) * healPerLevel);
        public float GetSoulReversalMultiplier(int level) => soulReversalDamageMultiplier + (Mathf.Max(0, level - 1) * soulReversalPerLevel);
    }

    public readonly struct SkillLevels
    {
        public readonly int fireClawLevel;
        public readonly int gooeyBoomLevel;
        public readonly int healLevel;
        public readonly int soulReversalLevel;

        public static SkillLevels Default => new SkillLevels(1, 1, 1, 1);

        public SkillLevels(int fireClawLevel, int gooeyBoomLevel, int healLevel, int soulReversalLevel)
        {
            this.fireClawLevel = Mathf.Max(1, fireClawLevel);
            this.gooeyBoomLevel = Mathf.Max(1, gooeyBoomLevel);
            this.healLevel = Mathf.Max(1, healLevel);
            this.soulReversalLevel = Mathf.Max(1, soulReversalLevel);
        }
    }

    [CreateAssetMenu(fileName = "SkillConfig", menuName = "YokaiBlast/Combat/Skill Config")]
    public sealed class SkillConfigSO : ScriptableObject
    {
        [Header("Fire Claw (Active + Burn)")]
        [SerializeField, Min(0.1f)] private float fireClawDamageMultiplier = 1.6f;
        [SerializeField, Min(0f)] private float fireClawDamagePerLevel = 0.25f;
        [SerializeField, Min(0.5f)] private float burnDamagePerTick = 5f;
        [SerializeField, Min(0.1f)] private float burnTickInterval = 1.0f;
        [SerializeField, Min(0.2f)] private float burnDuration = 3.0f;

        [Header("Gooey Boom (Active AoE + Slow)")]
        [SerializeField, Min(0.1f)] private float gooeyBoomDamageMultiplier = 1.2f;
        [SerializeField, Min(0f)] private float gooeyBoomDamagePerLevel = 0.20f;
        [SerializeField, Min(0.5f)] private float gooeyBoomAoeRadius = 2.5f;
        [SerializeField, Range(0.05f, 0.85f)] private float slowPercent = 0.45f;
        [SerializeField, Min(0.2f)] private float slowDuration = 3.5f;

        [Header("Heal (Active)")]
        [SerializeField, Min(1f)] private float healBaseAmount = 25f;
        [SerializeField, Min(0f)] private float healPerLevel = 8f;

        [Header("Soul Reversal (Ultimate)")]
        [SerializeField, Min(1f)] private float soulReversalDamageMultiplier = 1.75f;
        [SerializeField, Min(0f)] private float soulReversalPerLevel = 0.30f;
        [SerializeField, Min(1)] private int soulReversalAttackCount = 3;
        [SerializeField, Min(0.05f)] private float soulReversalAttackInterval = 0.4f;

        public SkillSettings ToSettings()
        {
            return new SkillSettings(
                fireClawDamageMultiplier,
                fireClawDamagePerLevel,
                burnDamagePerTick,
                burnTickInterval,
                burnDuration,
                gooeyBoomDamageMultiplier,
                gooeyBoomDamagePerLevel,
                gooeyBoomAoeRadius,
                slowPercent,
                slowDuration,
                healBaseAmount,
                healPerLevel,
                soulReversalDamageMultiplier,
                soulReversalPerLevel,
                soulReversalAttackCount,
                soulReversalAttackInterval);
        }
    }
}
