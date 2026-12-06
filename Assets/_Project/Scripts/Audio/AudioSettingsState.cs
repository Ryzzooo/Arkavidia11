using System;
using UnityEngine;

namespace YokaiBlast.Audio
{
    public sealed class AudioSettingsState
    {
        private const string BgmVolumeKey = "YokaiBlast.Audio.BgmVolume";
        private const string SfxVolumeKey = "YokaiBlast.Audio.SfxVolume";
        private const string MutedKey = "YokaiBlast.Audio.Muted";

        private readonly Func<string, float, float> loadFloat;
        private readonly Action<string, float> saveFloat;

        private float bgmVolume;
        private float sfxVolume;
        private bool isMuted;

        public float BgmVolume => bgmVolume;
        public float SfxVolume => sfxVolume;
        public bool IsMuted => isMuted;
        public float EffectiveBgmVolume => isMuted ? 0f : bgmVolume;
        public float EffectiveSfxVolume => isMuted ? 0f : sfxVolume;

        public event Action<float, float> OnVolumeChanged;

        public AudioSettingsState(
            Func<string, float, float> loadFloat = null,
            Action<string, float> saveFloat = null)
        {
            this.loadFloat = loadFloat ?? PlayerPrefs.GetFloat;
            this.saveFloat = saveFloat ?? ((key, value) =>
            {
                PlayerPrefs.SetFloat(key, value);
                PlayerPrefs.Save();
            });

            Load();
        }

        public void SetBgmVolume(float volume)
        {
            float clamped = Mathf.Clamp01(volume);
            if (Mathf.Approximately(bgmVolume, clamped)) return;

            bgmVolume = clamped;
            saveFloat(BgmVolumeKey, bgmVolume);
            OnVolumeChanged?.Invoke(EffectiveBgmVolume, EffectiveSfxVolume);
        }

        public void SetSfxVolume(float volume)
        {
            float clamped = Mathf.Clamp01(volume);
            if (Mathf.Approximately(sfxVolume, clamped)) return;

            sfxVolume = clamped;
            saveFloat(SfxVolumeKey, sfxVolume);
            OnVolumeChanged?.Invoke(EffectiveBgmVolume, EffectiveSfxVolume);
        }

        public void SetMuted(bool muted)
        {
            if (isMuted == muted) return;

            isMuted = muted;
            saveFloat(MutedKey, isMuted ? 1f : 0f);
            OnVolumeChanged?.Invoke(EffectiveBgmVolume, EffectiveSfxVolume);
        }

        public void Load()
        {
            bgmVolume = Mathf.Clamp01(loadFloat(BgmVolumeKey, 0.2f));
            sfxVolume = Mathf.Clamp01(loadFloat(SfxVolumeKey, 0.8f));
            isMuted = loadFloat(MutedKey, 0f) >= 0.5f;
        }
    }
}
