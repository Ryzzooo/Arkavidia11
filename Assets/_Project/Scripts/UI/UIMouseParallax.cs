using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace YokaiBlast.UI
{
    /// <summary>
    /// Reusable 2.5D cursor parallax + subtle ambient drift for layered uGUI screens.
    /// Pause via SetParallaxActive(false) while intro tweens own anchoredPosition.
    /// </summary>
    public sealed class UIMouseParallax : MonoBehaviour
    {
        [Serializable]
        public struct Layer
        {
            public RectTransform target;
            public Vector2 maxOffset;
            public float maxTiltZ;
            public Vector2 driftAmplitude;
            public float driftSpeed;
            public float phaseOffset;
        }

        [SerializeField] private Layer[] layers = Array.Empty<Layer>();
        [SerializeField] private float smoothing = 6f;
        [SerializeField] private float blendInDuration = 0.65f;
        [SerializeField] private bool invertDirection = true;

        private Vector2[] restPositions;
        private Quaternion[] restRotations;
        private Vector2 smoothedCursor;
        private float activeBlend;
        private bool parallaxActive = true;
        private bool restCaptured;

        private void Awake()
        {
            CaptureRestState();
        }

        public void CaptureRestState()
        {
            if (restCaptured || layers == null) return;
            restCaptured = true;

            restPositions = new Vector2[layers.Length];
            restRotations = new Quaternion[layers.Length];
            for (int i = 0; i < layers.Length; i++)
            {
                RectTransform rect = layers[i].target;
                if (rect == null) continue;
                restPositions[i] = rect.anchoredPosition;
                restRotations[i] = rect.localRotation;
            }
        }

        public void SetParallaxActive(bool active)
        {
            CaptureRestState();
            parallaxActive = active;
            if (active)
            {
                // Ramp in from 0 so handing off from entrance tweens never snaps.
                activeBlend = 0f;
            }
        }

        public Vector2 GetRestPosition(RectTransform target)
        {
            CaptureRestState();
            if (layers == null || restPositions == null || target == null)
            {
                return target != null ? target.anchoredPosition : Vector2.zero;
            }

            for (int i = 0; i < layers.Length; i++)
            {
                if (layers[i].target == target) return restPositions[i];
            }

            return target.anchoredPosition;
        }

        private void Update()
        {
            if (!parallaxActive || layers == null || layers.Length == 0) return;
            CaptureRestState();

            float dt = Time.unscaledDeltaTime;
            float t = Time.unscaledTime;

            Vector2 cursor = ReadNormalizedPointer();
            float damp = 1f - Mathf.Exp(-Mathf.Max(0.1f, smoothing) * dt);
            smoothedCursor = Vector2.Lerp(smoothedCursor, cursor, damp);

            activeBlend = blendInDuration > 0f
                ? Mathf.MoveTowards(activeBlend, 1f, dt / blendInDuration)
                : 1f;

            float dir = invertDirection ? -1f : 1f;
            Vector2 pan = smoothedCursor * (dir * activeBlend);

            for (int i = 0; i < layers.Length; i++)
            {
                Layer layer = layers[i];
                if (layer.target == null) continue;

                Vector2 offset = new Vector2(pan.x * layer.maxOffset.x, pan.y * layer.maxOffset.y);
                if (layer.driftSpeed > 0f)
                {
                    float phase = (t * layer.driftSpeed) + layer.phaseOffset;
                    offset.x += Mathf.Sin(phase) * layer.driftAmplitude.x * activeBlend;
                    offset.y += Mathf.Cos(phase * 0.85f) * layer.driftAmplitude.y * activeBlend;
                }

                layer.target.anchoredPosition = restPositions[i] + offset;

                if (Mathf.Abs(layer.maxTiltZ) > 0.001f)
                {
                    float tilt = -smoothedCursor.x * layer.maxTiltZ * activeBlend;
                    layer.target.localRotation = restRotations[i] * Quaternion.Euler(0f, 0f, tilt);
                }
            }
        }

        private static Vector2 ReadNormalizedPointer()
        {
            Pointer pointer = Pointer.current;
            if (pointer == null || Screen.width <= 0 || Screen.height <= 0) return Vector2.zero;

            Vector2 pos = pointer.position.ReadValue();
            return new Vector2(
                Mathf.Clamp((pos.x / Screen.width) * 2f - 1f, -1f, 1f),
                Mathf.Clamp((pos.y / Screen.height) * 2f - 1f, -1f, 1f));
        }
    }
}
