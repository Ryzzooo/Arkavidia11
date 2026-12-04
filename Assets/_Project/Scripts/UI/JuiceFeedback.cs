using System.Collections;
using TMPro;
using UnityEngine;

namespace YokaiBlast.UI
{
    public static class JuiceFeedback
    {
        public static Coroutine PlayScalePunch(MonoBehaviour host, Transform target, float peakScale, float duration)
        {
            if (host == null || !host.isActiveAndEnabled || target == null || duration <= 0f) return null;
            return host.StartCoroutine(ScalePunchRoutine(target, peakScale, duration));
        }

        public static Coroutine PlayHitFlashAndRecoil(
            MonoBehaviour host,
            UnityEngine.UI.Graphic graphic,
            RectTransform targetRect,
            Color baseColor,
            float flashDuration,
            float recoilPixels,
            Color? flashColor = null)
        {
            if (host == null || !host.isActiveAndEnabled) return null;
            return host.StartCoroutine(HitFlashRecoilRoutine(graphic, targetRect, baseColor, flashColor ?? Color.white, flashDuration, recoilPixels));
        }

        public static Coroutine PlayCameraShake(MonoBehaviour host, Transform cameraTransform, float intensity, float duration)
        {
            if (host == null || !host.isActiveAndEnabled || cameraTransform == null || intensity <= 0f || duration <= 0f)
            {
                return null;
            }

            return host.StartCoroutine(CameraShakeRoutine(cameraTransform, intensity, duration));
        }

        public static Coroutine PlayHitstop(MonoBehaviour host, float duration)
        {
            if (host == null || !host.isActiveAndEnabled || duration <= 0f) return null;
            return host.StartCoroutine(HitstopRoutine(duration));
        }

        public static void SpawnFloatingText(
            MonoBehaviour host,
            RectTransform parent,
            Vector2 anchoredPosition,
            string label,
            Color color,
            float fontSize = 26f,
            float lifetime = 0.7f)
        {
            if (host == null || !host.isActiveAndEnabled || parent == null) return;

            GameObject go = new GameObject("FloatingText", typeof(RectTransform), typeof(TextMeshProUGUI));
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = new Vector2(220f, 44f);

            TextMeshProUGUI text = go.GetComponent<TextMeshProUGUI>();
            text.text = label;
            text.color = color;
            text.fontSize = fontSize;
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;

            host.StartCoroutine(FloatAndFadeRoutine(rect, text, lifetime));
        }

        public static void SpawnSpriteBurst(
            MonoBehaviour host,
            RectTransform parent,
            Vector2 anchoredPosition,
            Sprite[] frames,
            Vector2 size,
            float frameDuration = 0.07f)
        {
            if (host == null || !host.isActiveAndEnabled || parent == null || frames == null || frames.Length == 0) return;

            GameObject go = new GameObject("HitVfx", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;
            rect.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-18f, 18f));

            UnityEngine.UI.Image img = go.GetComponent<UnityEngine.UI.Image>();
            img.preserveAspect = true;
            img.raycastTarget = false;

            host.StartCoroutine(SpriteBurstRoutine(rect, img, frames, Mathf.Max(0.02f, frameDuration)));
        }

        private static IEnumerator ScalePunchRoutine(Transform target, float peakScale, float duration)
        {
            Vector3 restScale = Vector3.one;
            Vector3 peak = restScale * Mathf.Max(1f, peakScale);
            float halfDuration = duration * 0.5f;

            float elapsed = 0f;
            while (elapsed < halfDuration && target != null)
            {
                elapsed += Time.unscaledDeltaTime;
                target.localScale = Vector3.Lerp(restScale, peak, Mathf.Clamp01(elapsed / halfDuration));
                yield return null;
            }

            elapsed = 0f;
            while (elapsed < halfDuration && target != null)
            {
                elapsed += Time.unscaledDeltaTime;
                target.localScale = Vector3.Lerp(peak, restScale, Mathf.Clamp01(elapsed / halfDuration));
                yield return null;
            }

            if (target != null) target.localScale = restScale;
        }

        private static IEnumerator HitFlashRecoilRoutine(
            UnityEngine.UI.Graphic graphic,
            RectTransform targetRect,
            Color baseColor,
            Color flashColor,
            float flashDuration,
            float recoilPixels)
        {
            Vector2 restPos = targetRect != null ? targetRect.anchoredPosition : Vector2.zero;
            if (graphic != null) graphic.color = flashColor;
            if (targetRect != null) targetRect.anchoredPosition = restPos + new Vector2(recoilPixels, 0f);

            float elapsed = 0f;
            float duration = Mathf.Max(0.02f, flashDuration);
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                if (graphic != null) graphic.color = Color.Lerp(flashColor, baseColor, t);
                if (targetRect != null) targetRect.anchoredPosition = Vector2.Lerp(restPos + new Vector2(recoilPixels, 0f), restPos, t);
                yield return null;
            }

            if (graphic != null) graphic.color = baseColor;
            if (targetRect != null) targetRect.anchoredPosition = restPos;
        }

        private static IEnumerator CameraShakeRoutine(Transform cameraTransform, float intensity, float duration)
        {
            Vector3 origin = cameraTransform.localPosition;
            float elapsed = 0f;

            while (elapsed < duration && cameraTransform != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float damper = 1f - Mathf.Clamp01(elapsed / duration);
                Vector2 offset = Random.insideUnitCircle * (intensity * damper);
                cameraTransform.localPosition = origin + new Vector3(offset.x, offset.y, 0f);
                yield return null;
            }

            if (cameraTransform != null) cameraTransform.localPosition = origin;
        }

        private static IEnumerator HitstopRoutine(float duration)
        {
            float previousScale = Time.timeScale;
            if (previousScale <= 0f) yield break;

            Time.timeScale = 0.05f;
            yield return new WaitForSecondsRealtime(Mathf.Min(duration, 0.08f));
            // Do not unpause if the player opened the pause menu during hitstop.
            if (Time.timeScale > 0f) Time.timeScale = previousScale;
        }

        private static IEnumerator FloatAndFadeRoutine(RectTransform rect, TextMeshProUGUI text, float lifetime)
        {
            Vector2 startPos = rect.anchoredPosition;
            Vector2 endPos = startPos + new Vector2(0f, 52f);
            Color startColor = text.color;
            float elapsed = 0f;

            while (elapsed < lifetime && rect != null && text != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / lifetime);
                rect.anchoredPosition = Vector2.Lerp(startPos, endPos, t);
                Color faded = startColor;
                faded.a = 1f - t;
                text.color = faded;
                yield return null;
            }

            if (rect != null) Object.Destroy(rect.gameObject);
        }

        private static IEnumerator SpriteBurstRoutine(RectTransform rect, UnityEngine.UI.Image img, Sprite[] frames, float frameDuration)
        {
            int count = frames.Length;
            for (int i = 0; i < count && rect != null && img != null; i++)
            {
                if (frames[i] == null) continue;
                img.sprite = frames[i];
                bool isLast = i == count - 1;
                float elapsed = 0f;
                while (elapsed < frameDuration && rect != null && img != null)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(elapsed / frameDuration);
                    float overallT = (i + t) / count;
                    rect.localScale = Vector3.one * Mathf.Lerp(0.85f, 1.15f, overallT);
                    if (isLast) img.color = new Color(1f, 1f, 1f, 1f - t);
                    yield return null;
                }
            }

            if (rect != null) Object.Destroy(rect.gameObject);
        }
    }
}
