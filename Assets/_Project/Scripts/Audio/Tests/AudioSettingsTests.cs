using System.Collections.Generic;
using NUnit.Framework;
using YokaiBlast.Core;

namespace YokaiBlast.Audio.Tests
{
    public sealed class AudioSettingsTests
    {
        [Test]
        public void AudioLibrary_MapsSkillsAndEnemyAttackTagsToDistinctSfx()
        {
            Assert.AreEqual(SfxId.FireClaw, AudioLibrarySO.GetSkillSfx(SkillType.FireClaw));
            Assert.AreEqual(SfxId.GooeyBoom, AudioLibrarySO.GetSkillSfx(SkillType.GooeyBoom));
            Assert.AreEqual(SfxId.Heal, AudioLibrarySO.GetSkillSfx(SkillType.Heal));

            Assert.AreEqual(SfxId.KodamaHeadbutt, AudioLibrarySO.GetEnemyAttackSfx("Headbutt"));
            Assert.AreEqual(SfxId.TenguWindSlash, AudioLibrarySO.GetEnemyAttackSfx("WindSlash"));
            Assert.AreEqual(SfxId.AmabieWaterSplash, AudioLibrarySO.GetEnemyAttackSfx("WaterSplash"));
            Assert.AreEqual(SfxId.UmibozuTentacleSlam, AudioLibrarySO.GetEnemyAttackSfx("TentacleSlam"));
            Assert.AreEqual(SfxId.HitImpact, AudioLibrarySO.GetEnemyAttackSfx("UnknownTag"));
            Assert.AreEqual(SfxId.HitImpact, AudioLibrarySO.GetEnemyAttackSfx(null));
        }

        [Test]
        public void AudioSettingsState_ClampsPersistsAndMutesCleanly()
        {
            Dictionary<string, float> prefs = new Dictionary<string, float>();
            float Load(string key, float fallback) => prefs.TryGetValue(key, out float val) ? val : fallback;
            void Save(string key, float val) => prefs[key] = val;

            AudioSettingsState state = new AudioSettingsState(Load, Save);
            Assert.AreEqual(0.8f, state.BgmVolume, 0.001f);
            Assert.AreEqual(0.8f, state.SfxVolume, 0.001f);

            state.SetBgmVolume(1.5f);
            state.SetSfxVolume(-0.2f);
            Assert.AreEqual(1f, state.BgmVolume, 0.001f);
            Assert.AreEqual(0f, state.SfxVolume, 0.001f);

            state.SetSfxVolume(0.6f);
            state.SetMuted(true);
            Assert.AreEqual(0f, state.EffectiveBgmVolume, 0.001f);
            Assert.AreEqual(0f, state.EffectiveSfxVolume, 0.001f);

            // Reloading from persisted storage keeps both mute state and underlying slider values.
            AudioSettingsState reloaded = new AudioSettingsState(Load, Save);
            Assert.IsTrue(reloaded.IsMuted);
            Assert.AreEqual(1f, reloaded.BgmVolume, 0.001f);
            Assert.AreEqual(0.6f, reloaded.SfxVolume, 0.001f);

            reloaded.SetMuted(false);
            Assert.AreEqual(1f, reloaded.EffectiveBgmVolume, 0.001f);
            Assert.AreEqual(0.6f, reloaded.EffectiveSfxVolume, 0.001f);
        }
    }
}
