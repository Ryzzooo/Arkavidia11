using System;
using UnityEngine;
using YokaiBlast.Core;

namespace YokaiBlast.Progression
{
    public sealed class ProgressionService
    {
        private const string SavePrefKey = "YokaiBlast.PlayerProgress.v2";

        private static readonly int MaxCampaignStageIndex = (int)StageId.Chapter6;

        private readonly ProgressionSettings settings;
        private readonly Func<string> loadJson;
        private readonly Action<string> saveJson;

        private PlayerProgressData data;

        public ProgressionSettings Settings => settings;
        public PlayerProgressData Data => data;
        public int Gold => data.gold;
        public int Exp => data.exp;
        public int PlayerLevel => data.playerLevel;
        public int StatPoints => data.statPoints;
        public int ExpToNextLevel => settings.GetExpToNextLevel(data.playerLevel);
        public bool IsMaxPlayerLevel => data.playerLevel >= settings.maxPlayerLevel;
        public int HpLevel => data.hpLevel;
        public int AtkLevel => data.atkLevel;
        public float CurrentMaxHp => settings.GetMaxHp(data.hpLevel, data.playerLevel);
        public float CurrentAttackPower => settings.GetAttackPower(data.atkLevel, data.playerLevel);
        public float MaxUltiEnergy => settings.maxUltiEnergy;
        public StageId HighestUnlockedStage => (StageId)data.highestUnlockedStageIndex;
        public bool IsTutorialCompleted => data.tutorialCompleted;

        public event Action<int, int> OnCurrencyChanged;
        public event Action<int, int> OnLeveledUp;
        public event Action OnProgressUpdated;
        public event Action<StageId> OnStageUnlocked;

        public ProgressionService(
            ProgressionSettings settings,
            Func<string> loadJson = null,
            Action<string> saveJson = null)
        {
            this.settings = settings;
            // PlayerPrefs + JSON works identically on PC and WebGL without filesystem sync issues.
            this.loadJson = loadJson ?? (() => PlayerPrefs.GetString(SavePrefKey, string.Empty));
            this.saveJson = saveJson ?? (json =>
            {
                PlayerPrefs.SetString(SavePrefKey, json);
                PlayerPrefs.Save();
            });

            Load();
        }

        public void AddRewards(int goldAmount, int expAmount)
        {
            int addedGold = Mathf.Max(0, goldAmount);
            int addedExp = Mathf.Max(0, expAmount);
            if (addedGold == 0 && addedExp == 0) return;

            data.gold += addedGold;
            data.exp += addedExp;
            int gainedStatPoints = ApplyPendingLevelUps();

            Save();
            OnCurrencyChanged?.Invoke(data.gold, data.exp);
            if (gainedStatPoints > 0)
            {
                OnLeveledUp?.Invoke(data.playerLevel, gainedStatPoints);
            }

            OnProgressUpdated?.Invoke();
        }

        public int GetStatLevel(StatUpgradeType statType)
        {
            return statType == StatUpgradeType.Hp ? data.hpLevel : data.atkLevel;
        }

        public int GetStatUpgradeCost(StatUpgradeType statType)
        {
            return settings.statUpgradePointCost;
        }

        public bool CanUpgradeStat(StatUpgradeType statType)
        {
            int level = GetStatLevel(statType);
            return level < settings.maxUpgradeLevel && data.statPoints >= settings.statUpgradePointCost;
        }

        public bool TryUpgradeStat(StatUpgradeType statType)
        {
            if (!CanUpgradeStat(statType)) return false;

            data.statPoints -= settings.statUpgradePointCost;
            if (statType == StatUpgradeType.Hp)
            {
                data.hpLevel++;
            }
            else
            {
                data.atkLevel++;
            }

            Save();
            OnProgressUpdated?.Invoke();
            return true;
        }

        public int GetSkillLevel(SkillUpgradeType skillType)
        {
            switch (skillType)
            {
                case SkillUpgradeType.FireClaw: return data.fireClawLevel;
                case SkillUpgradeType.GooeyBoom: return data.gooeyBoomLevel;
                case SkillUpgradeType.Heal: return data.healLevel;
                case SkillUpgradeType.SoulReversal: return data.soulReversalLevel;
                default: return 1;
            }
        }

        public int GetSkillUpgradeCost(SkillUpgradeType skillType)
        {
            int level = GetSkillLevel(skillType);
            return skillType == SkillUpgradeType.SoulReversal
                ? settings.GetUltiUpgradeGoldCost(level)
                : settings.GetSkillUpgradeGoldCost(level);
        }

        public bool CanUpgradeSkill(SkillUpgradeType skillType)
        {
            int level = GetSkillLevel(skillType);
            return level < settings.maxUpgradeLevel && data.gold >= GetSkillUpgradeCost(skillType);
        }

        public bool TryUpgradeSkill(SkillUpgradeType skillType)
        {
            if (!CanUpgradeSkill(skillType)) return false;

            data.gold -= GetSkillUpgradeCost(skillType);
            switch (skillType)
            {
                case SkillUpgradeType.FireClaw:
                    data.fireClawLevel++;
                    break;
                case SkillUpgradeType.GooeyBoom:
                    data.gooeyBoomLevel++;
                    break;
                case SkillUpgradeType.Heal:
                    data.healLevel++;
                    break;
                case SkillUpgradeType.SoulReversal:
                    data.soulReversalLevel++;
                    break;
            }

            Save();
            OnCurrencyChanged?.Invoke(data.gold, data.exp);
            OnProgressUpdated?.Invoke();
            return true;
        }

        public bool IsStageUnlocked(StageId stageId)
        {
            if (stageId == StageId.EndlessForest)
            {
                return data.highestUnlockedStageIndex >= (int)StageId.Chapter4;
            }

            if (stageId == StageId.EndlessSea)
            {
                return data.endlessSeaUnlocked;
            }

            return (int)stageId <= data.highestUnlockedStageIndex;
        }

        public StageId GetQuickPlayStage()
        {
            return (StageId)data.highestUnlockedStageIndex;
        }

        public int GetEndlessBestWave(StageId stageId)
        {
            if (stageId == StageId.EndlessForest) return data.endlessForestBestWave;
            if (stageId == StageId.EndlessSea) return data.endlessSeaBestWave;
            return 0;
        }

        public bool TryRecordEndlessWave(StageId stageId, int waveReached)
        {
            int wave = Mathf.Max(0, waveReached);
            if (wave <= 0 || !stageId.IsEndless()) return false;

            if (stageId == StageId.EndlessForest)
            {
                if (wave <= data.endlessForestBestWave) return false;
                data.endlessForestBestWave = wave;
            }
            else if (stageId == StageId.EndlessSea)
            {
                if (wave <= data.endlessSeaBestWave) return false;
                data.endlessSeaBestWave = wave;
            }

            Save();
            OnProgressUpdated?.Invoke();
            return true;
        }

        public bool MarkStageCleared(StageId clearedStage)
        {
            if (clearedStage.IsEndless()) return false;

            if (clearedStage == StageId.Chapter6)
            {
                if (!data.endlessSeaUnlocked)
                {
                    data.endlessSeaUnlocked = true;
                    Save();
                    OnStageUnlocked?.Invoke(StageId.EndlessSea);
                    OnProgressUpdated?.Invoke();
                }

                return false;
            }

            int nextIndex = (int)clearedStage + 1;
            if (nextIndex > MaxCampaignStageIndex || nextIndex <= data.highestUnlockedStageIndex)
            {
                return false;
            }

            data.highestUnlockedStageIndex = nextIndex;
            Save();

            StageId unlockedStage = (StageId)nextIndex;
            OnStageUnlocked?.Invoke(unlockedStage);
            if (clearedStage == StageId.Chapter3)
            {
                OnStageUnlocked?.Invoke(StageId.EndlessForest);
            }

            OnProgressUpdated?.Invoke();
            return true;
        }

        public void MarkTutorialCompleted()
        {
            if (data.tutorialCompleted) return;
            data.tutorialCompleted = true;
            Save();
        }

        public void Save()
        {
            string json = JsonUtility.ToJson(data);
            saveJson(json);
        }

        public void Load()
        {
            string rawJson = loadJson();
            if (string.IsNullOrWhiteSpace(rawJson))
            {
                data = PlayerProgressData.CreateDefault();
                return;
            }

            try
            {
                PlayerProgressData loaded = JsonUtility.FromJson<PlayerProgressData>(rawJson);
                data = loaded ?? PlayerProgressData.CreateDefault();
                data.Sanitize(MaxCampaignStageIndex, settings.maxPlayerLevel);
                if (ApplyPendingLevelUps() > 0)
                {
                    Save();
                }
            }
            catch (Exception)
            {
                // Corrupt save must never crash startup; fall back cleanly to default progress.
                data = PlayerProgressData.CreateDefault();
            }
        }

        public void ResetProgress()
        {
            data = PlayerProgressData.CreateDefault();
            Save();
            OnCurrencyChanged?.Invoke(data.gold, data.exp);
            OnProgressUpdated?.Invoke();
        }

        private int ApplyPendingLevelUps()
        {
            int gainedPoints = 0;
            while (data.playerLevel < settings.maxPlayerLevel)
            {
                int requiredExp = settings.GetExpToNextLevel(data.playerLevel);
                if (data.exp < requiredExp) break;

                data.exp -= requiredExp;
                data.playerLevel++;
                data.statPoints += settings.statPointsPerLevel;
                gainedPoints += settings.statPointsPerLevel;
            }

            return gainedPoints;
        }
    }
}
