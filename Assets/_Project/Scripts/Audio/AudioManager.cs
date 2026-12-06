using UnityEngine;
using YokaiBlast.Core;

namespace YokaiBlast.Audio
{
    public sealed class AudioManager : MonoBehaviour
    {
        [SerializeField] private AudioLibrarySO library;
        [SerializeField] private AudioSource bgmSource;
        [SerializeField] private AudioSource sfxSource;

        private AudioSettingsState settings;

        public AudioSettingsState Settings
        {
            get
            {
                EnsureInitialized();
                return settings;
            }
        }

        private void Awake()
        {
            EnsureInitialized();
        }

        public void SetLibrary(AudioLibrarySO audioLibrary)
        {
            library = audioLibrary;
        }

        public void PlayMenuBgm()
        {
            if (library != null) PlayBgm(library.MenuBgm);
        }

        public void PlayStageBgm(StageId stageId)
        {
            if (library != null) PlayBgm(library.GetStageBgm(stageId));
        }

        public void PlayBgm(AudioClip clip, bool loop = true)
        {
            EnsureInitialized();
            if (clip == null) return;
            if (bgmSource.clip == clip && bgmSource.isPlaying) return;

            bgmSource.clip = clip;
            bgmSource.loop = loop;
            bgmSource.volume = settings.EffectiveBgmVolume;
            bgmSource.Play();
        }

        public void StopBgm()
        {
            if (bgmSource != null) bgmSource.Stop();
        }

        public void PlaySfx(SfxId sfxId, float pitchJitter = 0.05f)
        {
            EnsureInitialized();
            if (library == null) return;

            AudioClip clip = library.GetSfx(sfxId);
            if (clip == null) return;

            float jitter = Mathf.Clamp(pitchJitter, 0f, 0.25f);
            sfxSource.pitch = jitter > 0f ? 1f + Random.Range(-jitter, jitter) : 1f;
            sfxSource.PlayOneShot(clip, settings.EffectiveSfxVolume);
        }

        public void PlaySfxWithPitch(SfxId sfxId, float pitch, float pitchJitter = 0f)
        {
            EnsureInitialized();
            if (library == null) return;

            AudioClip clip = library.GetSfx(sfxId);
            if (clip == null) return;

            float jitter = Mathf.Clamp(pitchJitter, 0f, 0.25f);
            float finalPitch = jitter > 0f ? pitch + Random.Range(-jitter, jitter) : pitch;
        
            sfxSource.pitch = Mathf.Clamp(finalPitch, 0.5f, 3f);
            sfxSource.PlayOneShot(clip, settings.EffectiveSfxVolume);
        }

        public void SetBgmVolume(float volume)
        {
            EnsureInitialized();
            settings.SetBgmVolume(volume);
        }

        public void SetSfxVolume(float volume)
        {
            EnsureInitialized();
            settings.SetSfxVolume(volume);
        }

        public void SetMuted(bool muted)
        {
            EnsureInitialized();
            settings.SetMuted(muted);
        }

        private void EnsureInitialized()
        {
            if (bgmSource == null)
            {
                bgmSource = gameObject.AddComponent<AudioSource>();
                bgmSource.playOnAwake = false;
                bgmSource.loop = true;
            }

            if (sfxSource == null)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
                sfxSource.playOnAwake = false;
                sfxSource.loop = false;
            }

            if (settings == null)
            {
                settings = new AudioSettingsState();
                settings.OnVolumeChanged += ApplyVolumes;
                ApplyVolumes(settings.EffectiveBgmVolume, settings.EffectiveSfxVolume);
            }
        }

        private void ApplyVolumes(float effectiveBgm, float effectiveSfx)
        {
            if (bgmSource != null) bgmSource.volume = effectiveBgm;
            if (sfxSource != null) sfxSource.volume = effectiveSfx;
        }
    }
}
