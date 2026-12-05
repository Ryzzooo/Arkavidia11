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
        public int playerLevel = 1;
        public int statPoints;
        public int hpLevel = 1;
        public int atkLevel = 1;
        public int fireClawLevel = 1;
        public int gooeyBoomLevel = 1;
        public int healLevel = 1;
        public int soulReversalLevel = 1;
        public int highestUnlockedStageIndex;
        public bool endlessSeaUnlocked;
        public int endlessForestBestWave;
        public int endlessSeaBestWave;
        public bool tutorialCompleted;

        public void Sanitize(int maxStageIndex, int maxPlayerLevel)
        {
            gold = Mathf.Max(0, gold);
            exp = Mathf.Max(0, exp);
            playerLevel = Mathf.Clamp(playerLevel, 1, Mathf.Max(1, maxPlayerLevel));
            statPoints = Mathf.Max(0, statPoints);
            hpLevel = Mathf.Max(1, hpLevel);
            atkLevel = Mathf.Max(1, atkLevel);
            fireClawLevel = Mathf.Max(1, fireClawLevel);
            gooeyBoomLevel = Mathf.Max(1, gooeyBoomLevel);
            healLevel = Mathf.Max(1, healLevel);
            soulReversalLevel = Mathf.Max(1, soulReversalLevel);
            highestUnlockedStageIndex = Mathf.Clamp(highestUnlockedStageIndex, 0, Mathf.Max(0, maxStageIndex));
            endlessForestBestWave = Mathf.Max(0, endlessForestBestWave);
            endlessSeaBestWave = Mathf.Max(0, endlessSeaBestWave);
        }

        public static PlayerProgressData CreateDefault()
        {
            return new PlayerProgressData
            {
                gold = 0,
                exp = 0,
                playerLevel = 1,
                statPoints = 0,
                hpLevel = 1,
                atkLevel = 1,
                fireClawLevel = 1,
                gooeyBoomLevel = 1,
                healLevel = 1,
                soulReversalLevel = 1,
                highestUnlockedStageIndex = (int)StageId.Chapter1
            };
        }
    }
}
