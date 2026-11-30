using UnityEngine;

namespace YokaiBlast.Core
{
    [CreateAssetMenu(fileName = "JuiceConfig", menuName = "YokaiBlast/Config/Juice Config")]
    public sealed class JuiceConfigSO : ScriptableObject
    {
        [Header("Combat Hit Feedback")]
        [SerializeField, Min(0f)] private float hitFlashDuration = 0.08f;
        [SerializeField, Min(0f)] private float hitKnockbackDistance = 0.18f;
        [SerializeField, Min(0f)] private float cameraShakeIntensity = 0.12f;
        [SerializeField, Min(0f)] private float cameraShakeDuration = 0.12f;

        [Header("Puzzle & Skill Feedback")]
        [SerializeField, Range(0f, 0.1f)] private float hitstopDuration = 0.03f;
        [SerializeField, Min(0f)] private float tilePopDuration = 0.12f;
        [SerializeField, Range(1f, 1.4f)] private float dragLiftScale = 1.12f;
        [SerializeField, Range(1f, 1.4f)] private float placePunchScale = 1.08f;

        public float HitFlashDuration => hitFlashDuration;
        public float HitKnockbackDistance => hitKnockbackDistance;
        public float CameraShakeIntensity => cameraShakeIntensity;
        public float CameraShakeDuration => cameraShakeDuration;
        public float HitstopDuration => hitstopDuration;
        public float TilePopDuration => tilePopDuration;
        public float DragLiftScale => dragLiftScale;
        public float PlacePunchScale => placePunchScale;
    }
}
