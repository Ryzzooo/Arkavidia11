using System;
using UnityEngine;

namespace YokaiBlast.UI
{
    /// <summary>
    /// Reusable multi-layer UV-scrolling parallax for uGUI combat arenas (Forest, Sea, etc.).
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
            public float initialOffsetX;
            public bool preserveTextureAspect;
        }

        [SerializeField] private Layer[] layers = Array.Empty<Layer>();
        [SerializeField] private float scrollAccel = 4.5f;

        private float[] scrollOffsets;
        private float[] uvWidths;
        private float currentScrollFactor;
        private float targetScrollFactor;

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

        public void ResetScroll()
        {
            currentScrollFactor = 0f;
            targetScrollFactor = 0f;
            SyncLayers(resetOffsets: true);
        }

        private void Update()
        {
            if (layers == null || layers.Length == 0) return;
            if (scrollOffsets == null || scrollOffsets.Length != layers.Length) SyncLayers(resetOffsets: true);

            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (targetScrollFactor > 0f || currentScrollFactor > 0f)
            {
                float damp = 1f - Mathf.Exp(-Mathf.Max(0.1f, scrollAccel) * dt);
                currentScrollFactor = Mathf.Lerp(currentScrollFactor, targetScrollFactor, damp);
                // Snap near-zero decay so idle layers stop rebuilding RawImage meshes.
                if (targetScrollFactor == 0f && currentScrollFactor < 0.001f) currentScrollFactor = 0f;
            }

            for (int i = 0; i < layers.Length; i++)
            {
                UnityEngine.UI.RawImage img = layers[i].image;
                if (img == null) continue;

                float speed = (layers[i].scrollSpeed * currentScrollFactor) + layers[i].ambientSpeed;
                if (Mathf.Approximately(speed, 0f)) continue;

                scrollOffsets[i] = Mathf.Repeat(scrollOffsets[i] + (speed * dt), 1f);
                img.uvRect = new Rect(scrollOffsets[i], 0f, uvWidths[i], 1f);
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
                if (allocated || resetOffsets) scrollOffsets[i] = layers[i].initialOffsetX;

                UnityEngine.UI.RawImage img = layers[i].image;
                if (img == null) continue;

                float width = img.uvRect.width > 0.001f ? img.uvRect.width : 1f;
                if (layers[i].preserveTextureAspect && img.texture != null)
                {
                    Rect rect = img.rectTransform.rect;
                    if (rect.height > 1f && img.texture.height > 0)
                    {
                        float texAspect = (float)img.texture.width / img.texture.height;
                        if (texAspect > 0.01f) width = (rect.width / rect.height) / texAspect;
                    }
                }

                uvWidths[i] = width;
                img.uvRect = new Rect(scrollOffsets[i], 0f, width, 1f);
            }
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
