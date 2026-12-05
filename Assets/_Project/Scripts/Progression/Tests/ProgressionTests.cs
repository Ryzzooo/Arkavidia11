using NUnit.Framework;
using YokaiBlast.Core;

namespace YokaiBlast.Progression.Tests
{
    public sealed class ProgressionTests
    {
        [Test]
        public void ExpAccumulation_LevelsUpAt50Then80AndGrantsThreeStatPointsPerLevel()
        {
            string savedJson = string.Empty;
            ProgressionSettings settings = ProgressionSettings.Default;
            ProgressionService service = new ProgressionService(settings, () => savedJson, json => savedJson = json);

            Assert.AreEqual(1, service.PlayerLevel);
            Assert.AreEqual(0, service.StatPoints);
            Assert.AreEqual(50, service.ExpToNextLevel);

            int levelUpCount = 0;
            int lastGainedPoints = 0;
            service.OnLeveledUp += (_, gained) =>
            {
                levelUpCount++;
                lastGainedPoints = gained;
            };

            // 49 EXP stays at Lv.1 with 0 points.
            service.AddRewards(goldAmount: 0, expAmount: 49);
            Assert.AreEqual(1, service.PlayerLevel);
            Assert.AreEqual(49, service.Exp);
            Assert.AreEqual(0, service.StatPoints);

            // +1 EXP reaches 50 -> Lv.2 (+3 points), next threshold is 80 EXP.
            service.AddRewards(goldAmount: 0, expAmount: 1);
            Assert.AreEqual(2, service.PlayerLevel);
            Assert.AreEqual(0, service.Exp);
            Assert.AreEqual(3, service.StatPoints);
            Assert.AreEqual(80, service.ExpToNextLevel);
            Assert.AreEqual(1, levelUpCount);
            Assert.AreEqual(3, lastGainedPoints);

            // +85 EXP -> Lv.3 (+3 points, total 6), 5 leftover EXP, next threshold 110 EXP.
            service.AddRewards(goldAmount: 0, expAmount: 85);
            Assert.AreEqual(3, service.PlayerLevel);
            Assert.AreEqual(5, service.Exp);
            Assert.AreEqual(6, service.StatPoints);
            Assert.AreEqual(110, service.ExpToNextLevel);
        }

        [Test]
        public void LargeExpDrop_HandlesMultipleLevelUpsInOneCall()
        {
            string savedJson = string.Empty;
            ProgressionService service = new ProgressionService(ProgressionSettings.Default, () => savedJson, json => savedJson = json);

            // 50 (Lv1->2) + 80 (Lv2->3) + 12 leftover = 142 EXP -> straight to Lv.3 with 6 points.
            service.AddRewards(goldAmount: 0, expAmount: 142);

            Assert.AreEqual(3, service.PlayerLevel);
            Assert.AreEqual(12, service.Exp);
            Assert.AreEqual(6, service.StatPoints);
            Assert.AreEqual(110, service.ExpToNextLevel);
        }

        [Test]
        public void StatUpgrades_SpendStatPointsAndScaleHpAndAttack()
        {
            string savedJson = string.Empty;
            ProgressionSettings settings = ProgressionSettings.Default;
            ProgressionService service = new ProgressionService(settings, () => savedJson, json => savedJson = json);

            // Cannot upgrade HP or ATK without stat points.
            Assert.IsFalse(service.TryUpgradeStat(StatUpgradeType.Hp));
            Assert.IsFalse(service.TryUpgradeStat(StatUpgradeType.Attack));

            // Level up once -> 3 stat points: spend 2 on HP and 1 on ATK.
            service.AddRewards(goldAmount: 0, expAmount: 50);
            Assert.AreEqual(3, service.StatPoints);

            Assert.IsTrue(service.TryUpgradeStat(StatUpgradeType.Hp));
            Assert.IsTrue(service.TryUpgradeStat(StatUpgradeType.Hp));
            Assert.IsTrue(service.TryUpgradeStat(StatUpgradeType.Attack));
            Assert.AreEqual(0, service.StatPoints);
            Assert.IsFalse(service.TryUpgradeStat(StatUpgradeType.Attack));

            Assert.AreEqual(3, service.HpLevel);
            Assert.AreEqual(2, service.AtkLevel);
            Assert.AreEqual(
                settings.baseMaxHp + settings.naturalHpPerPlayerLevel + (2 * settings.hpPerLevel),
                service.CurrentMaxHp,
                0.01f);
            Assert.AreEqual(
                settings.baseAttackPower + settings.naturalAttackPerPlayerLevel + settings.attackPerLevel,
                service.CurrentAttackPower,
                0.01f);
        }

        [Test]
        public void SkillAndUltiUpgrades_SpendGoldAndRejectWhenShort()
        {
            string savedJson = string.Empty;
            ProgressionService service = new ProgressionService(ProgressionSettings.Default, () => savedJson, json => savedJson = json);

            int fireCost = service.GetSkillUpgradeCost(SkillUpgradeType.FireClaw);
            int ultiCost = service.GetSkillUpgradeCost(SkillUpgradeType.SoulReversal);

            service.AddRewards(goldAmount: fireCost + ultiCost - 1, expAmount: 0);
            Assert.IsTrue(service.TryUpgradeSkill(SkillUpgradeType.FireClaw));
            Assert.AreEqual(2, service.GetSkillLevel(SkillUpgradeType.FireClaw));

            Assert.IsFalse(service.TryUpgradeSkill(SkillUpgradeType.SoulReversal));
            Assert.AreEqual(1, service.GetSkillLevel(SkillUpgradeType.SoulReversal));

            service.AddRewards(goldAmount: 1, expAmount: 0);
            Assert.IsTrue(service.TryUpgradeSkill(SkillUpgradeType.SoulReversal));
            Assert.AreEqual(2, service.GetSkillLevel(SkillUpgradeType.SoulReversal));
            Assert.AreEqual(0, service.Gold);
        }

        [Test]
        public void StageUnlock_UnlocksChaptersContinuouslyAndClampsAtChapter6()
        {
            string savedJson = string.Empty;
            ProgressionService service = new ProgressionService(ProgressionSettings.Default, () => savedJson, json => savedJson = json);

            Assert.IsTrue(service.IsStageUnlocked(StageId.Chapter1));
            Assert.IsFalse(service.IsStageUnlocked(StageId.Chapter2));
            Assert.AreEqual(StageId.Chapter1, service.GetQuickPlayStage());

            StageId? unlockedEventStage = null;
            service.OnStageUnlocked += stage => unlockedEventStage = stage;

            Assert.IsTrue(service.MarkStageCleared(StageId.Chapter1));
            Assert.AreEqual(StageId.Chapter2, unlockedEventStage);
            Assert.IsTrue(service.MarkStageCleared(StageId.Chapter2));
            Assert.IsTrue(service.MarkStageCleared(StageId.Chapter3));
            Assert.IsTrue(service.MarkStageCleared(StageId.Chapter4));
            Assert.IsTrue(service.MarkStageCleared(StageId.Chapter5));
            Assert.AreEqual(StageId.Chapter6, service.GetQuickPlayStage());

            Assert.IsFalse(service.MarkStageCleared(StageId.Chapter6));
            Assert.AreEqual(StageId.Chapter6, service.HighestUnlockedStage);
        }

        [Test]
        public void SaveAndLoad_PersistsLevelAndStatPointsAndRecoversFromCorruptJson()
        {
            string storage = string.Empty;
            ProgressionService writer = new ProgressionService(ProgressionSettings.Default, () => storage, json => storage = json);
            writer.AddRewards(goldAmount: 150, expAmount: 70); // Lv.2, 20 leftover EXP, 3 stat points
            writer.TryUpgradeStat(StatUpgradeType.Hp);         // 2 stat points left
            writer.MarkStageCleared(StageId.Chapter1);

            ProgressionService reader = new ProgressionService(ProgressionSettings.Default, () => storage, json => storage = json);
            Assert.AreEqual(150, reader.Gold);
            Assert.AreEqual(2, reader.PlayerLevel);
            Assert.AreEqual(20, reader.Exp);
            Assert.AreEqual(2, reader.StatPoints);
            Assert.AreEqual(2, reader.HpLevel);
            Assert.AreEqual(StageId.Chapter2, reader.HighestUnlockedStage);

            storage = "{not-valid-json";
            ProgressionService recovered = new ProgressionService(ProgressionSettings.Default, () => storage, json => storage = json);
            Assert.AreEqual(0, recovered.Gold);
            Assert.AreEqual(1, recovered.PlayerLevel);
            Assert.AreEqual(0, recovered.StatPoints);
            Assert.AreEqual(1, recovered.HpLevel);
            Assert.AreEqual(StageId.Chapter1, recovered.HighestUnlockedStage);
        }

        [Test]
        public void EndlessUnlocksAndBestWave_UnlockPerRegionBossAndPersistRecord()
        {
            string storage = string.Empty;
            ProgressionService service = new ProgressionService(ProgressionSettings.Default, () => storage, json => storage = json);

            Assert.IsFalse(service.IsStageUnlocked(StageId.EndlessForest));
            Assert.IsFalse(service.IsStageUnlocked(StageId.EndlessSea));

            service.MarkStageCleared(StageId.Chapter1);
            service.MarkStageCleared(StageId.Chapter2);
            Assert.IsFalse(service.IsStageUnlocked(StageId.EndlessForest));

            service.MarkStageCleared(StageId.Chapter3);
            Assert.IsTrue(service.IsStageUnlocked(StageId.EndlessForest));
            Assert.IsFalse(service.IsStageUnlocked(StageId.EndlessSea));
            Assert.AreEqual(StageId.Chapter4, service.GetQuickPlayStage());

            service.MarkStageCleared(StageId.Chapter4);
            service.MarkStageCleared(StageId.Chapter5);
            Assert.IsFalse(service.IsStageUnlocked(StageId.EndlessSea));

            service.MarkStageCleared(StageId.Chapter6);
            Assert.IsTrue(service.IsStageUnlocked(StageId.EndlessSea));
            Assert.AreEqual(StageId.Chapter6, service.GetQuickPlayStage());

            Assert.IsTrue(service.TryRecordEndlessWave(StageId.EndlessForest, 7));
            Assert.IsFalse(service.TryRecordEndlessWave(StageId.EndlessForest, 5));
            Assert.IsTrue(service.TryRecordEndlessWave(StageId.EndlessSea, 12));

            ProgressionService reloaded = new ProgressionService(ProgressionSettings.Default, () => storage, json => storage = json);
            Assert.IsTrue(reloaded.IsStageUnlocked(StageId.EndlessForest));
            Assert.IsTrue(reloaded.IsStageUnlocked(StageId.EndlessSea));
            Assert.AreEqual(7, reloaded.GetEndlessBestWave(StageId.EndlessForest));
            Assert.AreEqual(12, reloaded.GetEndlessBestWave(StageId.EndlessSea));

            Assert.IsFalse(reloaded.IsTutorialCompleted);
            reloaded.MarkTutorialCompleted();
            ProgressionService afterTutorial = new ProgressionService(ProgressionSettings.Default, () => storage, json => storage = json);
            Assert.IsTrue(afterTutorial.IsTutorialCompleted);
        }
    }
}
