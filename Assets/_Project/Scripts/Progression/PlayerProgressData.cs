using System;
using UnityEngine;
using YokaiBlast.Core;

namespace YokaiBlast.Progression
{
    public enum StatUpgradeType
    {
        Hp,
        Attack
    }

    public enum SkillUpgradeType
    {
        FireClaw,
        GooeyBoom,
        Heal,
        SoulReversal
    }

    [Serializable]
    public sealed class PlayerProgressData
    {
        public int gold;
        public int exp;
        public int hpLevel = 1;
        public int atkLevel = 1;
        public int fireClawLevel = 1;
        public int gooeyBoomLevel = 1;
        public int healLevel = 1;
        public int soulReversalLevel = 1;
        public int highestUnlockedStageIndex;

        public void Sanitize(int maxStageIndex)
        {
            gold = Mathf.Max(0, gold);
            exp = Mathf.Max(0, exp);
            hpLevel = Mathf.Max(1, hpLevel);
            atkLevel = Mathf.Max(1, atkLevel);
            fireClawLevel = Mathf.Max(1, fireClawLevel);
            gooeyBoomLevel = Mathf.Max(1, gooeyBoomLevel);
            healLevel = Mathf.Max(1, healLevel);
            soulReversalLevel = Mathf.Max(1, soulReversalLevel);
            highestUnlockedStageIndex = Mathf.Clamp(highestUnlockedStageIndex, 0, Mathf.Max(0, maxStageIndex));
        }

        public static PlayerProgressData CreateDefault()
        {
            return new PlayerProgressData
            {
                gold = 0,
                exp = 0,
                hpLevel = 1,
                atkLevel = 1,
                fireClawLevel = 1,
                gooeyBoomLevel = 1,
                healLevel = 1,
                soulReversalLevel = 1,
                highestUnlockedStageIndex = (int)StageId.Forest
            };
        }
    }
}
