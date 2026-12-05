using System;
using UnityEngine;

namespace YokaiBlast.Animation
{
    public enum SpriteAnimState { Idle, Walk, Attack, Hurt, Death, SkillAttack }

    [Serializable]
    public sealed class SpriteClip
    {
        public SpriteAnimState state;
        public Sprite[] frames;
        public float fps = 8f;
        public bool loop = true;
    }

    [CreateAssetMenu(menuName = "YokaiBlast/Sprite Animation Set")]
    public sealed class SpriteAnimationSetSO : ScriptableObject
    {
        [SerializeField] private SpriteClip[] clips;

        public bool TryGetClip(SpriteAnimState state, out SpriteClip clip)
        {
            if (clips != null)
            {
                for (int i = 0; i < clips.Length; i++)
                {
                    if (clips[i].state == state && clips[i].frames != null && clips[i].frames.Length > 0)
                    {
                        clip = clips[i];
                        return true;
                    }
                }
            }
            clip = null;
            return false;
        }
    }
}