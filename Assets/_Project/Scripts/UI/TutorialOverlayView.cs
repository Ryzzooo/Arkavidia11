using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace YokaiBlast.UI
{
    /// <summary>
    /// Non-blocking tutorial overlay with target-cell spotlight frame, source highlight, hint banner, and animated drag cursor.
    /// </summary>
    public sealed class TutorialOverlayView : MonoBehaviour
    {
        private const float GrabDuration = 0.28f;
        private const float DragDuration = 0.96f;
        private const float ReleaseDuration = 0.34f;
        private const float ResetDuration = 0.24f;
        private const float CycleDuration = GrabDuration + DragDuration + ReleaseDuration + ResetDuration;

        [Header("Assets")]
        [SerializeField] private Texture2D cursorTexture;
        [SerializeField] private TMP_FontAsset hintFont;

        [Header("Style")]
        [SerializeField] private Vector2 cursorSize = new Vector2(88f, 88f);
        [SerializeField] private Color targetHighlightColor = new Color(1f, 0.86f, 0.24f, 1f);
        [SerializeField] private Color sourceGlowColor = new Color(1f, 0.92f, 0.45f, 0.72f);
        [SerializeField] private Color ghostTileColor = new Color(0.98f, 0.78f, 0.30f, 0.72f);
        [SerializeField] private string hintText = "Drag the block to the highlighted box to attack!";

        private RectTransform overlayRect;
        private RectTransform sourceRect;
        private RectTransform targetRect;

        private RectTransform targetHighlightRoot;
        private Image targetFillImage;
        private Image[] targetBorders;
        private RectTransform sourceGlowRoot;
        private Image sourceGlowImage;
        private RectTransform hintBannerRoot;
        private TMP_Text hintLabel;
        private RectTransform ghostTileRect;
        private Image ghostTileImage;
        private RectTransform cursorRect;
        private RawImage cursorRawImage;

        private bool isShowing;
        private bool isDragging;
        private float cycleTimer;

        public bool IsShowing => isShowing;

        public void Show(RectTransform sourceSlotRect, RectTransform targetCellRect)
        {
            sourceRect = sourceSlotRect;
            targetRect = targetCellRect;
            isShowing = sourceRect != null && targetRect != null;
            isDragging = false;
            cycleTimer = 0f;

            if (!isShowing)
            {
                Hide();
                return;
            }

            EnsureVisuals();
            gameObject.SetActive(true);
            UpdateOverlayVisuals(0f);
        }

        public void SetDragging(bool dragging)
        {
            if (!isShowing) return;
            if (isDragging == dragging) return;

            isDragging = dragging;
            if (!isDragging) cycleTimer = 0f;
            SetCursorVisible(!isDragging);
        }

        public void Hide()
        {
            isShowing = false;
            isDragging = false;
            sourceRect = null;
            targetRect = null;
            if (this != null && gameObject != null) gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if (!isShowing || Time.timeScale <= 0f) return;
            if (sourceRect == null || targetRect == null)
            {
                Hide();
                return;
            }

            cycleTimer = (cycleTimer + Time.unscaledDeltaTime) % CycleDuration;
            UpdateOverlayVisuals(cycleTimer);
        }

        private void UpdateOverlayVisuals(float tCycle)
        {
            if (overlayRect == null) return;

            Vector2 sourceCenter = WorldCenterToOverlayLocal(sourceRect, out Vector2 sourceSize);
            Vector2 targetCenter = WorldCenterToOverlayLocal(targetRect, out Vector2 targetSize);

            float pulse = 0.5f + (0.5f * Mathf.Sin(Time.unscaledTime * 6f));

            if (targetHighlightRoot != null)
            {
                targetHighlightRoot.anchoredPosition = targetCenter;
                targetHighlightRoot.sizeDelta = targetSize + new Vector2(8f, 8f);
                targetHighlightRoot.localScale = Vector3.one * Mathf.Lerp(1f, 1.08f, pulse);

                if (targetFillImage != null)
                {
                    Color fill = targetHighlightColor;
                    fill.a = Mathf.Lerp(0.16f, 0.36f, pulse);
                    targetFillImage.color = fill;
                }

                if (targetBorders != null)
                {
                    Color border = targetHighlightColor;
                    border.a = Mathf.Lerp(0.75f, 1f, pulse);
                    for (int i = 0; i < targetBorders.Length; i++)
                    {
                        if (targetBorders[i] != null) targetBorders[i].color = border;
                    }
                }
            }

            if (sourceGlowRoot != null)
            {
                sourceGlowRoot.gameObject.SetActive(!isDragging);
                sourceGlowRoot.anchoredPosition = sourceCenter;
                float glowDim = Mathf.Clamp(Mathf.Min(sourceSize.x, sourceSize.y) * 0.72f, 76f, 136f);
                sourceGlowRoot.sizeDelta = new Vector2(glowDim, glowDim);
                sourceGlowRoot.localScale = Vector3.one * Mathf.Lerp(0.96f, 1.08f, pulse);
                if (sourceGlowImage != null)
                {
                    Color glow = sourceGlowColor;
                    glow.a = Mathf.Lerp(0.18f, 0.40f, pulse);
                    sourceGlowImage.color = glow;
                }
            }

            if (hintBannerRoot != null)
            {
                float bannerY = Mathf.Min((overlayRect.rect.height * 0.5f) - 110f, targetCenter.y + (targetSize.y * 0.5f) + 56f);
                hintBannerRoot.anchoredPosition = new Vector2(0f, bannerY);
            }

            if (isDragging)
            {
                SetCursorVisible(false);
                return;
            }

            SetCursorVisible(true);
            UpdateAnimatedCursor(tCycle, sourceCenter, targetCenter, targetSize);
        }

        private void UpdateAnimatedCursor(float tCycle, Vector2 sourceCenter, Vector2 targetCenter, Vector2 targetSize)
        {
            Vector2 pos;
            float cursorScale;
            float cursorAlpha = 1f;
            float ghostAlpha = 0f;

            if (tCycle < GrabDuration)
            {
                float p = Mathf.Clamp01(tCycle / GrabDuration);
                pos = sourceCenter;
                cursorScale = Mathf.Lerp(1.08f, 0.86f, p);
                ghostAlpha = p * 0.70f;
            }
            else if (tCycle < GrabDuration + DragDuration)
            {
                float p = Mathf.Clamp01((tCycle - GrabDuration) / DragDuration);
                float eased = p * p * (3f - (2f * p));
                pos = Vector2.Lerp(sourceCenter, targetCenter, eased);
                // Slight horizontal curve makes the drag gesture feel hand-guided rather than robotic.
                pos.x += Mathf.Sin(eased * Mathf.PI) * 26f;
                cursorScale = 0.86f;
                ghostAlpha = 0.72f;
            }
            else if (tCycle < GrabDuration + DragDuration + ReleaseDuration)
            {
                float p = Mathf.Clamp01((tCycle - GrabDuration - DragDuration) / ReleaseDuration);
                pos = targetCenter;
                cursorScale = Mathf.Lerp(0.86f, 1.06f, p);
                ghostAlpha = Mathf.Lerp(0.72f, 0.25f, p);
            }
            else
            {
                float p = Mathf.Clamp01((tCycle - GrabDuration - DragDuration - ReleaseDuration) / ResetDuration);
                pos = targetCenter;
                cursorScale = 1.06f;
                cursorAlpha = 1f - p;
                ghostAlpha = (1f - p) * 0.25f;
            }

            if (ghostTileRect != null && ghostTileImage != null)
            {
                ghostTileRect.anchoredPosition = pos;
                ghostTileRect.sizeDelta = targetSize * 0.86f;
                Color gColor = ghostTileColor;
                gColor.a = ghostAlpha;
                ghostTileImage.color = gColor;
            }

            if (cursorRect != null && cursorRawImage != null)
            {
                cursorRect.anchoredPosition = pos;
                cursorRect.localScale = Vector3.one * cursorScale;
                cursorRawImage.color = new Color(1f, 1f, 1f, cursorAlpha);
            }
        }

        private void SetCursorVisible(bool visible)
        {
            if (cursorRect != null) cursorRect.gameObject.SetActive(visible);
            if (ghostTileRect != null) ghostTileRect.gameObject.SetActive(visible);
        }

        private Vector2 WorldCenterToOverlayLocal(RectTransform target, out Vector2 localSize)
        {
            Vector3[] corners = new Vector3[4];
            target.GetWorldCorners(corners);
            Vector3 bl = overlayRect.InverseTransformPoint(corners[0]);
            Vector3 tr = overlayRect.InverseTransformPoint(corners[2]);
            localSize = new Vector2(Mathf.Abs(tr.x - bl.x), Mathf.Abs(tr.y - bl.y));
            return new Vector2((bl.x + tr.x) * 0.5f, (bl.y + tr.y) * 0.5f);
        }

        private void EnsureVisuals()
        {
            if (overlayRect == null)
            {
                overlayRect = GetComponent<RectTransform>();
                overlayRect.anchorMin = Vector2.zero;
                overlayRect.anchorMax = Vector2.one;
                overlayRect.offsetMin = Vector2.zero;
                overlayRect.offsetMax = Vector2.zero;
            }

            CanvasGroup cg = GetComponent<CanvasGroup>();
            if (cg == null) cg = gameObject.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            cg.interactable = false;

            if (sourceGlowRoot == null)
            {
                GameObject go = CreateNonBlockingUi("SourceSlotGlow", overlayRect, out sourceGlowRoot);
                sourceGlowImage = go.AddComponent<Image>();
                sourceGlowImage.raycastTarget = false;
                sourceGlowImage.color = sourceGlowColor;
            }

            if (targetHighlightRoot == null)
            {
                GameObject go = CreateNonBlockingUi("TargetCellHighlight", overlayRect, out targetHighlightRoot);
                targetFillImage = go.AddComponent<Image>();
                targetFillImage.raycastTarget = false;
                targetFillImage.color = new Color(targetHighlightColor.r, targetHighlightColor.g, targetHighlightColor.b, 0.25f);

                const float thickness = 5f;
                targetBorders = new Image[4];
                targetBorders[0] = CreateBorderEdge(targetHighlightRoot, "Top", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -thickness), Vector2.zero);
                targetBorders[1] = CreateBorderEdge(targetHighlightRoot, "Bottom", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, thickness));
                targetBorders[2] = CreateBorderEdge(targetHighlightRoot, "Left", new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(thickness, 0f));
                targetBorders[3] = CreateBorderEdge(targetHighlightRoot, "Right", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-thickness, 0f), Vector2.zero);
            }

            if (hintBannerRoot == null)
            {
                GameObject bannerGo = CreateNonBlockingUi("HintBanner", overlayRect, out hintBannerRoot);
                hintBannerRoot.sizeDelta = new Vector2(680f, 56f);
                Image bg = bannerGo.AddComponent<Image>();
                bg.color = new Color(0.08f, 0.06f, 0.12f, 0.86f);
                bg.raycastTarget = false;

                CreateBorderEdge(hintBannerRoot, "Accent", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 3f));

                GameObject textGo = CreateNonBlockingUi("HintText", hintBannerRoot, out RectTransform textRt);
                textRt.anchorMin = Vector2.zero;
                textRt.anchorMax = Vector2.one;
                textRt.offsetMin = new Vector2(16f, 4f);
                textRt.offsetMax = new Vector2(-16f, -4f);

                hintLabel = textGo.AddComponent<TextMeshProUGUI>();
                if (hintFont != null) hintLabel.font = hintFont;
                hintLabel.text = hintText;
                hintLabel.fontSize = 24f;
                hintLabel.fontStyle = FontStyles.Bold;
                hintLabel.alignment = TextAlignmentOptions.Center;
                hintLabel.color = new Color(1f, 0.94f, 0.72f, 1f);
                hintLabel.raycastTarget = false;
            }

            if (ghostTileRect == null)
            {
                GameObject go = CreateNonBlockingUi("DragGhostTile", overlayRect, out ghostTileRect);
                ghostTileImage = go.AddComponent<Image>();
                ghostTileImage.color = ghostTileColor;
                ghostTileImage.raycastTarget = false;
            }

            if (cursorRect == null)
            {
                GameObject go = CreateNonBlockingUi("TutorialCursor", overlayRect, out cursorRect);
                cursorRect.sizeDelta = cursorSize;
                // Align pivot to the top-left tip of Kursor.png so the leaf tip points directly at the block/cell.
                cursorRect.pivot = new Vector2(0.14f, 0.86f);
                cursorRawImage = go.AddComponent<RawImage>();
                cursorRawImage.texture = cursorTexture;
                cursorRawImage.color = Color.white;
                cursorRawImage.raycastTarget = false;
            }
        }

        private static GameObject CreateNonBlockingUi(string name, RectTransform parent, out RectTransform rt)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            return go;
        }

        private Image CreateBorderEdge(RectTransform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            Image img = go.GetComponent<Image>();
            img.color = targetHighlightColor;
            img.raycastTarget = false;
            return img;
        }
    }
}
