using NUnit.Framework;
using YokaiBlast.Core;

namespace YokaiBlast.Progression.Tests
{
    public sealed class ProgressionTests
    {
        [Test]
        public void StatUpgrades_SpendExpAndScaleHpAndAttack()
        {
            string savedJson = string.Empty;
            ProgressionSettings settings = ProgressionSettings.Default;
            ProgressionService service = new ProgressionService(settings, () => savedJson, json => savedJson = json);

            Assert.IsFalse(service.TryUpgradeStat(StatUpgradeType.Hp));

            int firstCost = service.GetStatUpgradeCost(StatUpgradeType.Hp);
            service.AddRewards(goldAmount: 0, expAmount: firstCost + service.GetStatUpgradeCost(StatUpgradeType.Attack));

            Assert.IsTrue(service.TryUpgradeStat(StatUpgradeType.Hp));
            Assert.IsTrue(service.TryUpgradeStat(StatUpgradeType.Attack));
            Assert.AreEqual(2, service.HpLevel);
            Assert.AreEqual(2, service.AtkLevel);
            Assert.AreEqual(settings.baseMaxHp + settings.hpPerLevel, service.CurrentMaxHp, 0.01f);
            Assert.AreEqual(settings.baseAttackPower + settings.attackPerLevel, service.CurrentAttackPower, 0.01f);
            Assert.AreEqual(0, service.Exp);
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

            // 1 gold short for Soul Reversal must fail cleanly.
            Assert.IsFalse(service.TryUpgradeSkill(SkillUpgradeType.SoulReversal));
            Assert.AreEqual(1, service.GetSkillLevel(SkillUpgradeType.SoulReversal));

            service.AddRewards(goldAmount: 1, expAmount: 0);
            Assert.IsTrue(service.TryUpgradeSkill(SkillUpgradeType.SoulReversal));
            Assert.AreEqual(2, service.GetSkillLevel(SkillUpgradeType.SoulReversal));
            Assert.AreEqual(0, service.Gold);
        }

        [Test]
        public void StageUnlock_UnlocksSeaAfterForestAndClampsAtFinalStage()
        {
            string savedJson = string.Empty;
            ProgressionService service = new ProgressionService(ProgressionSettings.Default, () => savedJson, json => savedJson = json);

            Assert.IsTrue(service.IsStageUnlocked(StageId.Forest));
            Assert.IsFalse(service.IsStageUnlocked(StageId.Sea));
            Assert.AreEqual(StageId.Forest, service.GetQuickPlayStage());

            StageId? unlockedEventStage = null;
            service.OnStageUnlocked += stage => unlockedEventStage = stage;

            Assert.IsTrue(service.MarkStageCleared(StageId.Forest));
            Assert.AreEqual(StageId.Sea, unlockedEventStage);
            Assert.IsTrue(service.IsStageUnlocked(StageId.Sea));
            Assert.AreEqual(StageId.Sea, service.GetQuickPlayStage());

            // Clearing the last stage again must not overflow or re-emit unlock.
            Assert.IsFalse(service.MarkStageCleared(StageId.Sea));
            Assert.AreEqual(StageId.Sea, service.HighestUnlockedStage);
        }

        [Test]
        public void SaveAndLoad_PersistsProgressAndRecoversFromCorruptJson()
        {
            string storage = string.Empty;
            ProgressionService writer = new ProgressionService(ProgressionSettings.Default, () => storage, json => storage = json);
            writer.AddRewards(goldAmount: 150, expAmount: 90);
            writer.TryUpgradeStat(StatUpgradeType.Hp);
            writer.MarkStageCleared(StageId.Forest);

            ProgressionService reader = new ProgressionService(ProgressionSettings.Default, () => storage, json => storage = json);
            Assert.AreEqual(150, reader.Gold);
            Assert.AreEqual(2, reader.HpLevel);
            Assert.AreEqual(StageId.Sea, reader.HighestUnlockedStage);

            // Corrupt JSON must fall back cleanly instead of crashing.
            storage = "{not-valid-json";
            ProgressionService recovered = new ProgressionService(ProgressionSettings.Default, () => storage, json => storage = json);
            Assert.AreEqual(0, recovered.Gold);
            Assert.AreEqual(1, recovered.HpLevel);
            Assert.AreEqual(StageId.Forest, recovered.HighestUnlockedStage);
        }
    }
}
