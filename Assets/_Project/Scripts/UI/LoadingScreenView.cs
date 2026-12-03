using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;

namespace YokaiBlast.UI
{
    public sealed class LoadingScreenView : MonoBehaviour
    {
        [Header("Text & Font")]
        [SerializeField] private TMP_Text titleLabel;
        [SerializeField] private TMP_Text statusLabel;
        [SerializeField] private Font customFont;
        [SerializeField] private string promptText = "PRESS ANY TO START";
        [SerializeField] private float simulatedLoadDuration = 0.45f;

        [Header("Animated Start Screen Art")]
        [SerializeField] private RectTransform tanukiRect;
        [SerializeField] private RectTransform leftBlocksRect;
        [SerializeField] private RectTransform rightBlocksRect;
        [SerializeField] private float tanukiFloatAmplitude = 18f;
        [SerializeField] private float blockFloatAmplitude = 16f;
        [SerializeField] private float floatSpeed = 2.0f;

        [Header("Optional Legacy Hooks")]
        [SerializeField] private UnityEngine.UI.Image progressFill;
        [SerializeField] private UnityEngine.UI.Button clickToStartButton;

        private bool isReady;
        private bool restCaptured;
        private Vector2 tanukiRestPos;
        private Vector2 leftBlocksRestPos;
        private Vector2 rightBlocksRestPos;
        private Vector3 titleRestScale = Vector3.one;
        private Vector3 statusRestScale = Vector3.one;
        private TMP_FontAsset runtimeFontAsset;
        private IDisposable anyPressSubscription;

        public event Action OnStartClicked;

        public void ConfigureReferences(UnityEngine.UI.Image fill, TMP_Text status, UnityEngine.UI.Button startButton)
        {
            progressFill = fill;
            statusLabel = status;
            clickToStartButton = startButton;
        }

        private void Awake()
        {
            CaptureRestTransforms();
            ApplyCustomFont();
        }

        private void OnDisable()
        {
            UnsubscribeAnyPress();
            StopAllCoroutines();
        }

        private void OnDestroy()
        {
            UnsubscribeAnyPress();
            if (runtimeFontAsset != null) Destroy(runtimeFontAsset);
        }

        public void BeginLoading()
        {
            CaptureRestTransforms();
            ApplyCustomFont();
            UnsubscribeAnyPress();
            isReady = false;

            if (clickToStartButton != null && clickToStartButton.enabled)
            {
                clickToStartButton.onClick.RemoveAllListeners();
                clickToStartButton.onClick.AddListener(HandleStartTriggered);
                clickToStartButton.interactable = false;
            }

            StopAllCoroutines();
            if (isActiveAndEnabled && simulatedLoadDuration > 0f)
            {
                StartCoroutine(LoadRoutine());
            }
            else
            {
                MarkReady();
            }
        }

        private void Update()
        {
            float t = Time.unscaledTime;

            if (tanukiRect != null)
            {
                float wave = Mathf.Sin(t * floatSpeed);
                float breathe = Mathf.Sin(t * floatSpeed * 1.1f);
                tanukiRect.anchoredPosition = tanukiRestPos + new Vector2(0f, wave * tanukiFloatAmplitude);
                tanukiRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * floatSpeed * 0.72f) * 3.2f);
                tanukiRect.localScale = new Vector3(1f + (breathe * 0.025f), 1f - (breathe * 0.02f), 1f);
            }

            if (leftBlocksRect != null)
            {
                leftBlocksRect.anchoredPosition = leftBlocksRestPos + new Vector2(0f, Mathf.Sin((t * floatSpeed * 0.85f) + 0.9f) * blockFloatAmplitude);
                leftBlocksRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.15f) * 4.2f);
            }

            if (rightBlocksRect != null)
            {
                rightBlocksRect.anchoredPosition = rightBlocksRestPos + new Vector2(0f, Mathf.Sin((t * floatSpeed * 0.95f) + 2.7f) * (blockFloatAmplitude * 1.1f));
                rightBlocksRect.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Sin((t * 1.25f) + 0.5f) * 4.2f);
            }

            if (titleLabel != null)
            {
                float pulse = 1f + (Mathf.Sin(t * 1.8f) * 0.025f);
                titleLabel.rectTransform.localScale = titleRestScale * pulse;
                titleLabel.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.1f) * 1.2f);
            }

            if (isReady && statusLabel != null)
            {
                float blink = Mathf.Sin(t * 3.4f);
                statusLabel.alpha = 0.72f + (0.28f * blink);
                statusLabel.rectTransform.localScale = statusRestScale * (1f + (0.03f * blink));
            }
        }

        private IEnumerator LoadRoutine()
        {
            float elapsed = 0f;
            float duration = Mathf.Max(0.1f, simulatedLoadDuration);

            if (statusLabel != null) statusLabel.alpha = 0.85f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                if (progressFill != null) progressFill.fillAmount = t;
                if (statusLabel != null) statusLabel.text = $"LOADING... {Mathf.RoundToInt(t * 100f)}%";
                yield return null;
            }

            MarkReady();
        }

        private void MarkReady()
        {
            isReady = true;
            if (progressFill != null) progressFill.fillAmount = 1f;
            if (statusLabel != null)
            {
                statusLabel.text = promptText;
                statusLabel.alpha = 1f;
            }

            if (clickToStartButton != null && clickToStartButton.enabled)
            {
                clickToStartButton.interactable = true;
            }

            UnsubscribeAnyPress();
            anyPressSubscription = InputSystem.onAnyButtonPress.CallOnce(_ => HandleStartTriggered());
        }

        private void HandleStartTriggered()
        {
            if (!isReady) return;
            isReady = false;
            UnsubscribeAnyPress();
            OnStartClicked?.Invoke();
        }

        private void UnsubscribeAnyPress()
        {
            anyPressSubscription?.Dispose();
            anyPressSubscription = null;
        }

        private void CaptureRestTransforms()
        {
            if (restCaptured) return;
            restCaptured = true;

            if (tanukiRect != null) tanukiRestPos = tanukiRect.anchoredPosition;
            if (leftBlocksRect != null) leftBlocksRestPos = leftBlocksRect.anchoredPosition;
            if (rightBlocksRect != null) rightBlocksRestPos = rightBlocksRect.anchoredPosition;
            if (titleLabel != null) titleRestScale = titleLabel.rectTransform.localScale;
            if (statusLabel != null) statusRestScale = statusLabel.rectTransform.localScale;
        }

        private void ApplyCustomFont()
        {
            if (customFont == null || runtimeFontAsset != null) return;

            runtimeFontAsset = TMP_FontAsset.CreateFontAsset(customFont);
            if (runtimeFontAsset == null) return;

            // Configure outline directly on the runtime font material to avoid Awake-order NREs and leaked material clones.
            if (runtimeFontAsset.material != null)
            {
                ShaderUtilities.GetShaderPropertyIDs();
                runtimeFontAsset.material.EnableKeyword(ShaderUtilities.Keyword_Outline);
                runtimeFontAsset.material.SetColor(ShaderUtilities.ID_OutlineColor, new Color32(38, 18, 17, 255));
                runtimeFontAsset.material.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.20f);
            }

            ApplyFont(titleLabel);
            ApplyFont(statusLabel);
        }

        private void ApplyFont(TMP_Text label)
        {
            if (label == null || runtimeFontAsset == null) return;
            label.fontStyle = FontStyles.Normal;
            label.font = runtimeFontAsset;
        }
    }
}
