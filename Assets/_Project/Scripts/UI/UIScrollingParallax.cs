using System;
using UnityEngine;

namespace YokaiBlast.UI
{
    /// <summary>
    /// Reusable multi-layer UV-scrolling and wave-bobbing parallax for uGUI combat arenas (Forest, Sea, etc.).
    /// Textures must use horizontal Repeat wrap mode (wrapU = Repeat, wrapV = Clamp).
    /// </summary>
    public sealed class UIScrollingParallax : MonoBehaviour
    {
        [Serializable]
        public struct Layer
        {
            public UnityEngine.UI.RawImage image;
            public float scrollSpeed;
            public float ambientSpeed;
            public float waveSwayX;
            public float waveBobY;
            public float waveSpeed;
            public float initialOffsetX;
            public bool preserveTextureAspect;
        }

        [SerializeField] private Layer[] layers = Array.Empty<Layer>();
        [SerializeField] private float scrollAccel = 4.5f;

        private float[] scrollOffsets;
        private float[] uvWidths;
        private float currentScrollFactor;
        private float targetScrollFactor;
        private float waveTime;

        private void OnEnable()
        {
            SetExternalLayersActive(true);
            SyncLayers(resetOffsets: false);
        }

        private void OnDisable()
        {
            currentScrollFactor = 0f;
            targetScrollFactor = 0f;
            SetExternalLayersActive(false);
        }

        private void OnRectTransformDimensionsChange()
        {
            if (isActiveAndEnabled && scrollOffsets != null) SyncLayers(resetOffsets: false);
        }

        public void SetScrolling(bool scrolling) => targetScrollFactor = scrolling ? 1f : 0f;

        public void SetScrollFactor(float factor)
        {
            currentScrollFactor = Mathf.Clamp01(factor);
            targetScrollFactor = currentScrollFactor;
        }

        public void ResetScroll()
        {
            currentScrollFactor = 0f;
            targetScrollFactor = 0f;
            waveTime = 0f;
            SyncLayers(resetOffsets: true);
        }

        private void Update()
        {
            if (layers == null || layers.Length == 0) return;
            if (scrollOffsets == null || scrollOffsets.Length != layers.Length) SyncLayers(resetOffsets: true);

            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            waveTime += dt;

            if (targetScrollFactor > 0f || currentScrollFactor > 0f)
            {
                float damp = 1f - Mathf.Exp(-Mathf.Max(0.1f, scrollAccel) * dt);
                currentScrollFactor = Mathf.Lerp(currentScrollFactor, targetScrollFactor, damp);
                // Snap near-zero decay so idle layers stop rebuilding RawImage meshes.
                if (targetScrollFactor == 0f && currentScrollFactor < 0.001f) currentScrollFactor = 0f;
            }

            for (int i = 0; i < layers.Length; i++)
            {
                Layer layer = layers[i];
                if (layer.image == null) continue;

                float speed = (layer.scrollSpeed * currentScrollFactor) + layer.ambientSpeed;
                bool hasWave = layer.waveSpeed > 0f && (layer.waveSwayX > 0f || layer.waveBobY > 0f);
                if (Mathf.Approximately(speed, 0f) && !hasWave) continue;

                scrollOffsets[i] = Mathf.Repeat(scrollOffsets[i] + (speed * dt), 1f);
                layer.image.uvRect = BuildUvRect(layer, scrollOffsets[i], uvWidths[i], hasWave);
            }
        }

        private void SyncLayers(bool resetOffsets)
        {
            if (layers == null) return;
            bool allocated = scrollOffsets == null || scrollOffsets.Length != layers.Length;
            if (allocated)
            {
                scrollOffsets = new float[layers.Length];
                uvWidths = new float[layers.Length];
            }

            for (int i = 0; i < layers.Length; i++)
            {
                Layer layer = layers[i];
                if (allocated || resetOffsets) scrollOffsets[i] = layer.initialOffsetX;
                if (layer.image == null) continue;

                float width = layer.image.uvRect.width > 0.001f ? layer.image.uvRect.width : 1f;
                if (layer.preserveTextureAspect && layer.image.texture != null)
                {
                    Rect rect = layer.image.rectTransform.rect;
                    if (rect.height > 1f && layer.image.texture.height > 0)
                    {
                        float texAspect = (float)layer.image.texture.width / layer.image.texture.height;
                        if (texAspect > 0.01f) width = (rect.width / rect.height) / texAspect;
                    }
                }

                uvWidths[i] = width;
                bool hasWave = layer.waveSpeed > 0f && (layer.waveSwayX > 0f || layer.waveBobY > 0f);
                layer.image.uvRect = BuildUvRect(layer, scrollOffsets[i], width, hasWave);
            }
        }

        private Rect BuildUvRect(in Layer layer, float baseX, float width, bool hasWave)
        {
            if (!hasWave) return new Rect(baseX, 0f, width, 1f);

            float phase = (waveTime * layer.waveSpeed) + (layer.initialOffsetX * 6.2831853f);
            float uvX = baseX + (Mathf.Sin(phase) * layer.waveSwayX);
            // Keep uvY >= 0 so vertical Clamp never smears transparent bottom-edge pixels.
            float uvY = (1f + Mathf.Cos(phase)) * 0.5f * layer.waveBobY;
            return new Rect(uvX, uvY, width, 1f);
        }

        private void SetExternalLayersActive(bool active)
        {
            if (layers == null) return;
            for (int i = 0; i < layers.Length; i++)
            {
                UnityEngine.UI.RawImage img = layers[i].image;
                if (img != null && !img.transform.IsChildOf(transform))
                {
                    img.gameObject.SetActive(active);
                }
            }
        }
    }
}
