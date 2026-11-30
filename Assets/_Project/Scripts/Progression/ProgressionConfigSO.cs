using UnityEngine;

namespace YokaiBlast.Progression
{
    public readonly struct ProgressionSettings
    {
        public readonly float baseMaxHp;
        public readonly float hpPerLevel;
        public readonly float baseAttackPower;
        public readonly float attackPerLevel;
        public readonly float naturalHpPerPlayerLevel;
        public readonly float naturalAttackPerPlayerLevel;
        public readonly float maxUltiEnergy;

        public readonly int baseExpToLevelUp;
        public readonly int expStepPerLevel;
        public readonly int statPointsPerLevel;
        public readonly int statUpgradePointCost;
        public readonly int maxPlayerLevel;

        public readonly int skillUpgradeBaseGoldCost;
        public readonly int skillUpgradeGoldCostStep;
        public readonly int ultiUpgradeBaseGoldCost;
        public readonly int ultiUpgradeGoldCostStep;
        public readonly int maxUpgradeLevel;

        public static ProgressionSettings Default => new ProgressionSettings(
            100f, 20f, 15f, 1.0f, 24f,
            50, 30, 3, 1, 50,
            50, 35,
            80, 50,
            50,
            10f, 3f);

        public ProgressionSettings(
            float baseMaxHp,
            float hpPerLevel,
            float baseAttackPower,
            float attackPerLevel,
            float maxUltiEnergy,
            int baseExpToLevelUp,
            int expStepPerLevel,
            int statPointsPerLevel,
            int statUpgradePointCost,
            int maxPlayerLevel,
            int skillUpgradeBaseGoldCost,
            int skillUpgradeGoldCostStep,
            int ultiUpgradeBaseGoldCost,
            int ultiUpgradeGoldCostStep,
            int maxUpgradeLevel,
            float naturalHpPerPlayerLevel = 10f,
            float naturalAttackPerPlayerLevel = 3f)
        {
            this.baseMaxHp = Mathf.Max(10f, baseMaxHp);
            this.hpPerLevel = Mathf.Max(1f, hpPerLevel);
            this.baseAttackPower = Mathf.Max(1f, baseAttackPower);
            this.attackPerLevel = Mathf.Max(0.5f, attackPerLevel);
            this.naturalHpPerPlayerLevel = Mathf.Max(0f, naturalHpPerPlayerLevel);
            this.naturalAttackPerPlayerLevel = Mathf.Max(0f, naturalAttackPerPlayerLevel);
            this.maxUltiEnergy = Mathf.Max(4f, maxUltiEnergy);

            this.baseExpToLevelUp = Mathf.Max(1, baseExpToLevelUp);
            this.expStepPerLevel = Mathf.Max(0, expStepPerLevel);
            this.statPointsPerLevel = Mathf.Max(1, statPointsPerLevel);
            this.statUpgradePointCost = Mathf.Max(1, statUpgradePointCost);
            this.maxPlayerLevel = Mathf.Max(2, maxPlayerLevel);

            this.skillUpgradeBaseGoldCost = Mathf.Max(1, skillUpgradeBaseGoldCost);
            this.skillUpgradeGoldCostStep = Mathf.Max(0, skillUpgradeGoldCostStep);
            this.ultiUpgradeBaseGoldCost = Mathf.Max(1, ultiUpgradeBaseGoldCost);
            this.ultiUpgradeGoldCostStep = Mathf.Max(0, ultiUpgradeGoldCostStep);
            this.maxUpgradeLevel = Mathf.Max(2, maxUpgradeLevel);
        }

        public float GetMaxHp(int hpLevel, int playerLevel = 1) =>
            baseMaxHp
            + (Mathf.Max(0, playerLevel - 1) * naturalHpPerPlayerLevel)
            + (Mathf.Max(0, hpLevel - 1) * hpPerLevel);

        public float GetAttackPower(int atkLevel, int playerLevel = 1) =>
            baseAttackPower
            + (Mathf.Max(0, playerLevel - 1) * naturalAttackPerPlayerLevel)
            + (Mathf.Max(0, atkLevel - 1) * attackPerLevel);
        public int GetExpToNextLevel(int currentPlayerLevel) => baseExpToLevelUp + (Mathf.Max(0, currentPlayerLevel - 1) * expStepPerLevel);
        public int GetSkillUpgradeGoldCost(int currentLevel) => skillUpgradeBaseGoldCost + (Mathf.Max(0, currentLevel - 1) * skillUpgradeGoldCostStep);
        public int GetUltiUpgradeGoldCost(int currentLevel) => ultiUpgradeBaseGoldCost + (Mathf.Max(0, currentLevel - 1) * ultiUpgradeGoldCostStep);
    }

    [CreateAssetMenu(fileName = "ProgressionConfig", menuName = "YokaiBlast/Config/Progression Config")]
    public sealed class ProgressionConfigSO : ScriptableObject
    {
        [Header("Tanuki Base Stats")]
        [SerializeField, Min(10f)] private float baseMaxHp = 100f;
        [SerializeField, Min(1f)] private float hpPerLevel = 20f;
        [SerializeField, Min(1f)] private float baseAttackPower = 15f;
        [SerializeField, Min(0.5f)] private float attackPerLevel = 1.0f;
        [SerializeField, Min(0f)] private float naturalHpPerPlayerLevel = 10f;
        [SerializeField, Min(0f)] private float naturalAttackPerPlayerLevel = 3f;
        [SerializeField, Min(4f)] private float maxUltiEnergy = 24f;

        [Header("Player Leveling & Stat Points")]
        [SerializeField, Min(1)] private int baseExpToLevelUp = 50;
        [SerializeField, Min(0)] private int expStepPerLevel = 30;
        [SerializeField, Min(1)] private int statPointsPerLevel = 3;
        [SerializeField, Min(1)] private int statUpgradePointCost = 1;
        [SerializeField, Min(2)] private int maxPlayerLevel = 50;

        [Header("Skill & Ultimate Upgrade Costs (Gold)")]
        [SerializeField, Min(1)] private int skillUpgradeBaseGoldCost = 50;
        [SerializeField, Min(0)] private int skillUpgradeGoldCostStep = 35;
        [SerializeField, Min(1)] private int ultiUpgradeBaseGoldCost = 80;
        [SerializeField, Min(0)] private int ultiUpgradeGoldCostStep = 50;
        [SerializeField, Min(2)] private int maxUpgradeLevel = 50;

        public ProgressionSettings ToSettings()
        {
            return new ProgressionSettings(
                baseMaxHp,
                hpPerLevel,
                baseAttackPower,
                attackPerLevel,
                maxUltiEnergy,
                baseExpToLevelUp,
                expStepPerLevel,
                statPointsPerLevel,
                statUpgradePointCost,
                maxPlayerLevel,
                skillUpgradeBaseGoldCost,
                skillUpgradeGoldCostStep,
                ultiUpgradeBaseGoldCost,
                ultiUpgradeGoldCostStep,
                maxUpgradeLevel,
                naturalHpPerPlayerLevel,
                naturalAttackPerPlayerLevel);
        }
    }
}
