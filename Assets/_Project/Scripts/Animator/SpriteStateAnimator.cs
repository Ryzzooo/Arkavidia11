using UnityEngine;
using UnityEngine.UI;
using YokaiBlast.Animation;

namespace YokaiBlast.Animation
{
    [RequireComponent(typeof(Image))]
    public sealed class SpriteStateAnimator : MonoBehaviour
    {
        [SerializeField] private Image targetImage;
        [SerializeField] private SpriteAnimationSetSO animationSet;

        private SpriteAnimState baseState = SpriteAnimState.Idle;
        private SpriteClip currentClip;
        private SpriteAnimState currentState;
        private int frameIndex;
        private float timer;
        private bool finished;

        private void Awake()
        {
            if (targetImage == null) targetImage = GetComponent<Image>();
            if (animationSet != null) Play(SpriteAnimState.Idle);
        }

        /// Dipanggil saat dibuat lewat kode (enemy yang di-spawn runtime).
        public void Initialize(SpriteAnimationSetSO set)
        {
            if (targetImage == null) targetImage = GetComponent<Image>();
            animationSet = set;
            baseState = SpriteAnimState.Idle;
            Play(SpriteAnimState.Idle);
        }

        /// State yang berulang terus (Idle / Walk).
        public void SetBaseState(SpriteAnimState state)
        {
            if (baseState == state) return;
            baseState = state;
            if (currentClip == null || currentClip.loop) Play(state);
        }

        /// State sekali main (Attack, Hurt). Setelah selesai balik ke baseState.
        public void PlayOneShot(SpriteAnimState state)
        {
            if (animationSet == null || !animationSet.TryGetClip(state, out _)) return;
            Play(state);
        }

        public float GetClipDuration(SpriteAnimState state)
        {
            if (animationSet == null || !animationSet.TryGetClip(state, out SpriteClip clip)) return 0f;
            if (clip.frames == null || clip.frames.Length == 0) return 0f;
            return clip.frames.Length / Mathf.Max(1f, clip.fps);
        }

        private void Update()
        {
            if (currentClip == null || finished) return;
            if (currentClip.frames == null || currentClip.frames.Length == 0) return;

            float spf = 1f / Mathf.Max(1f, currentClip.fps);
            timer += Time.deltaTime;

            while (timer >= spf)
            {
                timer -= spf;
                frameIndex++;

                if (frameIndex >= currentClip.frames.Length)
                {
                    if (currentClip.loop)
                    {
                        frameIndex = 0;
                    }
                    else if (currentState == SpriteAnimState.Death)
                    {
                        frameIndex = currentClip.frames.Length - 1;   // tahan di frame terakhir
                        finished = true;
                        break;
                    }
                    else
                    {
                        Play(baseState);
                        return;
                    }
                }
            }
            ApplyFrame();
        }

        private void Play(SpriteAnimState state)
        {
            currentState = state;
            frameIndex = 0;
            timer = 0f;
            finished = false;

            if (animationSet == null || !animationSet.TryGetClip(state, out currentClip))
            {
                // fallback ke Idle kalau clip tidak ada
                animationSet?.TryGetClip(SpriteAnimState.Idle, out currentClip);
            }
            ApplyFrame();
        }

        private void ApplyFrame()
        {
            if (targetImage == null || currentClip?.frames == null || currentClip.frames.Length == 0) return;
            targetImage.sprite = currentClip.frames[Mathf.Clamp(frameIndex, 0, currentClip.frames.Length - 1)];
        }
    }
}