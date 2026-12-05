using System;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;

namespace YokaiBlast.UI
{
    public sealed class LoadingScreenView : MonoBehaviour
    {
        [Header("Text")]
        [SerializeField] private TMP_Text titleLabel;
        [SerializeField] private TMP_Text statusLabel;
        [SerializeField] private string promptText = "PRESS ANY TO START";
        [SerializeField] private Color32 textOutlineColor = new Color32(38, 18, 17, 255);
        [SerializeField] private float textOutlineWidth = 0.20f;

        [Header("Start Screen Layers")]
        [SerializeField] private UIMouseParallax mouseParallax;
        [SerializeField] private RectTransform backgroundRect;
        [SerializeField] private RectTransform cloudsBackRect;
        [SerializeField] private RectTransform cloudsFrontRect;
        [SerializeField] private RectTransform tanukiRect;
        [SerializeField] private RectTransform leftBlocksRect;
        [SerializeField] private RectTransform rightBlocksRect;

        [Header("Optional Legacy Hooks")]
        [SerializeField] private UnityEngine.UI.Image progressFill;
        [SerializeField] private UnityEngine.UI.Button clickToStartButton;

        private bool isReady;
        private bool scalesCaptured;
        private Vector3 backgroundRestScale = Vector3.one;
        private Vector3 cloudsBackRestScale = Vector3.one;
        private Vector3 cloudsFrontRestScale = Vector3.one;
        private Vector3 titleRestScale = Vector3.one;
        private Material outlineMaterial;
        private Sequence introSequence;
        private Sequence promptSequence;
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
            CaptureRestScales();
            mouseParallax?.CaptureRestState();
        }

        private void OnDisable()
        {
            StopAnimations();
            UnsubscribeAnyPress();
        }

        private void OnDestroy()
        {
            StopAnimations();
            UnsubscribeAnyPress();
            if (outlineMaterial != null) Destroy(outlineMaterial);
        }

        private void Update()
        {
            if (!isReady) return;

            Touchscreen touchScreen = Touchscreen.current;
            if (touchScreen != null && touchScreen.primaryTouch.press.wasPressedThisFrame)
            {
                HandleStartTriggered();
                return;
            }

            Pointer pointer = Pointer.current;
            if (pointer != null && pointer.press.wasPressedThisFrame)
            {
                HandleStartTriggered();
            }
        }

        public void BeginLoading()
        {
            CaptureRestScales();
            ApplyTextOutline();
            StopAnimations();
            UnsubscribeAnyPress();
            isReady = false;

            if (clickToStartButton != null && clickToStartButton.enabled)
            {
                clickToStartButton.onClick.RemoveAllListeners();
                clickToStartButton.onClick.AddListener(HandleStartTriggered);
                clickToStartButton.interactable = false;
            }

            if (progressFill != null) progressFill.fillAmount = 1f;
            if (statusLabel != null) statusLabel.text = promptText;

            if (!isActiveAndEnabled)
            {
                MarkReady();
                return;
            }

            PlayIntroChoreography();
        }

        private void PlayIntroChoreography()
        {
            // Pause parallax while PrimeTween drives the opening entrance to exact rest positions.
            mouseParallax?.SetParallaxActive(false);

            introSequence = Sequence.Create(useUnscaledTime: true);

            if (backgroundRect != null)
            {
                Vector3 startScale = backgroundRestScale * 1.05f;
                backgroundRect.localScale = startScale;
                introSequence.Insert(0f, Tween.Scale(backgroundRect, startScale, backgroundRestScale, 0.95f, Ease.OutCubic));
            }

            AddCurtainLayer(cloudsBackRect, cloudsBackRestScale, 1.09f, 0f, 0.85f);
            AddCurtainLayer(cloudsFrontRect, cloudsFrontRestScale, 1.10f, 0.06f, 0.88f);
            AddSlideLayer(tanukiRect, new Vector2(0f, -64f), 0.10f, 0.72f);
            AddSlideLayer(leftBlocksRect, new Vector2(-54f, 0f), 0.16f, 0.68f);
            AddSlideLayer(rightBlocksRect, new Vector2(54f, 0f), 0.16f, 0.68f);

            if (titleLabel != null)
            {
                RectTransform titleRect = titleLabel.rectTransform;
                Vector2 restPos = GetRestPos(titleRect);
                Vector2 startPos = restPos + new Vector2(0f, 28f);
                Vector3 startScale = titleRestScale * 1.07f;

                titleRect.anchoredPosition = startPos;
                titleRect.localScale = startScale;
                SetAlpha(titleLabel, 0f);

                introSequence.Insert(0.22f, Tween.UIAnchoredPosition(titleRect, startPos, restPos, 0.50f, Ease.OutCubic));
                introSequence.Insert(0.22f, Tween.Scale(titleRect, startScale, titleRestScale, 0.50f, Ease.OutCubic));
                introSequence.Insert(0.22f, Tween.Alpha(titleLabel, 0f, 1f, 0.36f, Ease.OutCubic));
            }

            if (statusLabel != null)
            {
                SetAlpha(statusLabel, 0f);
                introSequence.Insert(0.58f, Tween.Alpha(statusLabel, 0f, 1f, 0.36f, Ease.OutCubic));
            }

            introSequence.ChainCallback(this, self => self.MarkReady());
        }

        private void AddCurtainLayer(RectTransform rect, Vector3 restScale, float scaleMultiplier, float atTime, float duration)
        {
            if (rect == null) return;
            Vector3 startScale = restScale * scaleMultiplier;
            rect.anchoredPosition = GetRestPos(rect);
            rect.localScale = startScale;
            introSequence.Insert(atTime, Tween.Scale(rect, startScale, restScale, duration, Ease.OutCubic));

            UnityEngine.UI.Graphic graphic = rect.GetComponent<UnityEngine.UI.Graphic>();
            if (graphic != null)
            {
                SetAlpha(graphic, 0f);
                introSequence.Insert(atTime, Tween.Alpha(graphic, 0f, 1f, duration * 0.65f, Ease.OutCubic));
            }
        }

        private void AddSlideLayer(RectTransform rect, Vector2 startOffset, float atTime, float duration)
        {
            if (rect == null) return;
            Vector2 restPos = GetRestPos(rect);
            Vector2 startPos = restPos + startOffset;
            rect.anchoredPosition = startPos;
            introSequence.Insert(atTime, Tween.UIAnchoredPosition(rect, startPos, restPos, duration, Ease.OutCubic));

            UnityEngine.UI.Graphic graphic = rect.GetComponent<UnityEngine.UI.Graphic>();
            if (graphic != null)
            {
                SetAlpha(graphic, 0f);
                introSequence.Insert(atTime, Tween.Alpha(graphic, 0f, 1f, duration * 0.6f, Ease.OutCubic));
            }
        }

        private void MarkReady()
        {
            isReady = true;
            mouseParallax?.SetParallaxActive(true);

            if (clickToStartButton != null && clickToStartButton.enabled)
            {
                clickToStartButton.interactable = true;
            }

            if (statusLabel != null)
            {
                statusLabel.text = promptText;
                SetAlpha(statusLabel, 1f);

                promptSequence = Sequence.Create(cycles: -1, cycleMode: CycleMode.Restart, useUnscaledTime: true)
                    .ChainDelay(1.35f)
                    .Chain(Tween.Alpha(statusLabel, 1f, 0.26f, 0.50f, Ease.InOutSine))
                    .ChainDelay(0.15f)
                    .Chain(Tween.Alpha(statusLabel, 0.26f, 1f, 0.50f, Ease.InOutSine));
            }

            UnsubscribeAnyPress();
            anyPressSubscription = InputSystem.onAnyButtonPress.CallOnce(_ => HandleStartTriggered());
        }

        private void HandleStartTriggered()
        {
            if (!isReady) return;
            isReady = false;
            StopAnimations();
            UnsubscribeAnyPress();
            if (statusLabel != null) SetAlpha(statusLabel, 1f);
            OnStartClicked?.Invoke();
        }

        private void StopAnimations()
        {
            if (introSequence.isAlive) introSequence.Stop();
            if (promptSequence.isAlive) promptSequence.Stop();
        }

        private void UnsubscribeAnyPress()
        {
            anyPressSubscription?.Dispose();
            anyPressSubscription = null;
        }

        private void CaptureRestScales()
        {
            if (scalesCaptured) return;
            scalesCaptured = true;

            if (backgroundRect != null) backgroundRestScale = backgroundRect.localScale;
            if (cloudsBackRect != null) cloudsBackRestScale = cloudsBackRect.localScale;
            if (cloudsFrontRect != null) cloudsFrontRestScale = cloudsFrontRect.localScale;
            if (titleLabel != null) titleRestScale = titleLabel.rectTransform.localScale;
        }

        private Vector2 GetRestPos(RectTransform rect)
        {
            return mouseParallax != null ? mouseParallax.GetRestPosition(rect) : rect.anchoredPosition;
        }

        private void ApplyTextOutline()
        {
            if (outlineMaterial != null || titleLabel == null || titleLabel.fontSharedMaterial == null) return;

            // Clone one shared material so Kaph-Regular SDF stays clean for other screens.
            ShaderUtilities.GetShaderPropertyIDs();
            outlineMaterial = new Material(titleLabel.fontSharedMaterial);
            outlineMaterial.EnableKeyword(ShaderUtilities.Keyword_Outline);
            outlineMaterial.SetColor(ShaderUtilities.ID_OutlineColor, textOutlineColor);
            outlineMaterial.SetFloat(ShaderUtilities.ID_OutlineWidth, textOutlineWidth);

            titleLabel.fontStyle = FontStyles.Normal;
            titleLabel.fontSharedMaterial = outlineMaterial;

            if (statusLabel != null && statusLabel.font == titleLabel.font)
            {
                statusLabel.fontStyle = FontStyles.Normal;
                statusLabel.fontSharedMaterial = outlineMaterial;
            }
        }

        private static void SetAlpha(UnityEngine.UI.Graphic graphic, float alpha)
        {
            Color color = graphic.color;
            color.a = alpha;
            graphic.color = color;
        }
    }
}
