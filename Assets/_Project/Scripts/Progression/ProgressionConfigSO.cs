using UnityEngine;

namespace YokaiBlast.Progression
{
    public readonly struct ProgressionSettings
    {
        public readonly float baseMaxHp;
        public readonly float hpPerLevel;
        public readonly float baseAttackPower;
        public readonly float attackPerLevel;
        public readonly float maxUltiEnergy;
        public readonly int statUpgradeBaseExpCost;
        public readonly int statUpgradeExpCostStep;
        public readonly int skillUpgradeBaseGoldCost;
        public readonly int skillUpgradeGoldCostStep;
        public readonly int ultiUpgradeBaseGoldCost;
        public readonly int ultiUpgradeGoldCostStep;
        public readonly int maxUpgradeLevel;

        public static ProgressionSettings Default => new ProgressionSettings(
            100f, 20f, 15f, 4f, 24f,
            40, 25,
            50, 35,
            80, 50,
            20);

        public ProgressionSettings(
            float baseMaxHp,
            float hpPerLevel,
            float baseAttackPower,
            float attackPerLevel,
            float maxUltiEnergy,
            int statUpgradeBaseExpCost,
            int statUpgradeExpCostStep,
            int skillUpgradeBaseGoldCost,
            int skillUpgradeGoldCostStep,
            int ultiUpgradeBaseGoldCost,
            int ultiUpgradeGoldCostStep,
            int maxUpgradeLevel)
        {
            this.baseMaxHp = Mathf.Max(10f, baseMaxHp);
            this.hpPerLevel = Mathf.Max(1f, hpPerLevel);
            this.baseAttackPower = Mathf.Max(1f, baseAttackPower);
            this.attackPerLevel = Mathf.Max(0.5f, attackPerLevel);
            this.maxUltiEnergy = Mathf.Max(4f, maxUltiEnergy);
            this.statUpgradeBaseExpCost = Mathf.Max(1, statUpgradeBaseExpCost);
            this.statUpgradeExpCostStep = Mathf.Max(0, statUpgradeExpCostStep);
            this.skillUpgradeBaseGoldCost = Mathf.Max(1, skillUpgradeBaseGoldCost);
            this.skillUpgradeGoldCostStep = Mathf.Max(0, skillUpgradeGoldCostStep);
            this.ultiUpgradeBaseGoldCost = Mathf.Max(1, ultiUpgradeBaseGoldCost);
            this.ultiUpgradeGoldCostStep = Mathf.Max(0, ultiUpgradeGoldCostStep);
            this.maxUpgradeLevel = Mathf.Max(2, maxUpgradeLevel);
        }

        public float GetMaxHp(int hpLevel) => baseMaxHp + (Mathf.Max(0, hpLevel - 1) * hpPerLevel);
        public float GetAttackPower(int atkLevel) => baseAttackPower + (Mathf.Max(0, atkLevel - 1) * attackPerLevel);
        public int GetStatUpgradeExpCost(int currentLevel) => statUpgradeBaseExpCost + (Mathf.Max(0, currentLevel - 1) * statUpgradeExpCostStep);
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
        [SerializeField, Min(0.5f)] private float attackPerLevel = 4f;
        [SerializeField, Min(4f)] private float maxUltiEnergy = 24f;

        [Header("Upgrade Costs")]
        [SerializeField, Min(1)] private int statUpgradeBaseExpCost = 40;
        [SerializeField, Min(0)] private int statUpgradeExpCostStep = 25;
        [SerializeField, Min(1)] private int skillUpgradeBaseGoldCost = 50;
        [SerializeField, Min(0)] private int skillUpgradeGoldCostStep = 35;
        [SerializeField, Min(1)] private int ultiUpgradeBaseGoldCost = 80;
        [SerializeField, Min(0)] private int ultiUpgradeGoldCostStep = 50;
        [SerializeField, Min(2)] private int maxUpgradeLevel = 20;

        public ProgressionSettings ToSettings()
        {
            return new ProgressionSettings(
                baseMaxHp,
                hpPerLevel,
                baseAttackPower,
                attackPerLevel,
                maxUltiEnergy,
                statUpgradeBaseExpCost,
                statUpgradeExpCostStep,
                skillUpgradeBaseGoldCost,
                skillUpgradeGoldCostStep,
                ultiUpgradeBaseGoldCost,
                ultiUpgradeGoldCostStep,
                maxUpgradeLevel);
        }
    }
}
