using System.Collections;
using TMPro;
using UnityEngine;

namespace YokaiBlast.UI
{
    public static class JuiceFeedback
    {
        private static bool hitstopActive;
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
            float frameDuration = 0.15f,
            Vector2? pivot = null,
            bool pulseScale = true,
            Color? tint = null,
            bool flipX = false)
        {
            if (host == null || !host.isActiveAndEnabled || parent == null || frames == null || frames.Length == 0) return;

            UnityEngine.UI.Image img = CreateVfxImage(parent, "HitVfx", anchoredPosition, size);
            if (pivot.HasValue) img.rectTransform.pivot = pivot.Value;
            float signX = flipX ? -1f : 1f;
            if (flipX) img.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
            Color baseColor = tint ?? Color.white;
            img.color = baseColor;
            host.StartCoroutine(SpriteBurstRoutine(img.rectTransform, img, frames, Mathf.Max(0.02f, frameDuration), pulseScale, baseColor, signX));
        }

        public static void SpawnRisingSprite(
            MonoBehaviour host,
            RectTransform parent,
            Vector2 startPos,
            Sprite sprite,
            Vector2 size,
            float risePixels = 58f,
            float duration = 0.65f,
            float delay = 0f,
            Color? tint = null)
        {
            if (host == null || !host.isActiveAndEnabled || parent == null || sprite == null) return;
            host.StartCoroutine(RisingSpriteRoutine(parent, sprite, startPos, size, risePixels, duration, delay, tint ?? Color.white));
        }

        public static void SpawnArcProjectile(
            MonoBehaviour host,
            RectTransform parent,
            Vector2 startPos,
            Vector2 endPos,
            Sprite sprite,
            Vector2 size,
            float duration,
            float arcHeight = 64f,
            float spinDegrees = -540f,
            System.Action onImpact = null)
        {
            if (host == null || !host.isActiveAndEnabled || parent == null || sprite == null) return;
            host.StartCoroutine(ArcProjectileRoutine(parent, sprite, startPos, endPos, size, duration, arcHeight, spinDegrees, onImpact));
        }

        public static void SpawnProjectileVolley(
            MonoBehaviour host,
            RectTransform parent,
            Vector2 startPos,
            Vector2 endPos,
            Sprite[] sprites,
            int count = 6,
            float duration = 0.48f,
            float stagger = 0.035f,
            Vector2? spriteSize = null,
            Color? tint = null,
            float waveHeight = 28f,
            float waveCycles = 2f,
            bool flipX = false)
        {
            if (host == null || !host.isActiveAndEnabled || parent == null || sprites == null || sprites.Length == 0) return;

            Vector2 size = spriteSize ?? new Vector2(54f, 54f);
            Color baseTint = tint ?? Color.white;
            bool archOnly = waveCycles <= 1.1f;

            for (int i = 0; i < count; i++)
            {
                Sprite sprite = sprites[i % sprites.Length];
                if (sprite == null) continue;

                float delay = i * stagger;
                float sign = archOnly ? 1f : (i % 2 == 0 ? 1f : -1f);
                float waveAmp = sign * Random.Range(waveHeight * 0.65f, waveHeight * 1.35f);
                Vector2 spawnPos = startPos + new Vector2(Random.Range(-10f, 10f), Random.Range(-22f, 22f));
                Vector2 hitOffset = new Vector2(Random.Range(-10f, 10f), Random.Range(-20f, 20f));
                Vector2 scaledSize = size * Random.Range(0.8f, 1.25f);
                host.StartCoroutine(ProjectileRoutine(parent, sprite, spawnPos, endPos + hitOffset, duration, delay, waveAmp, waveCycles, scaledSize, baseTint, flipX));
            }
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
            // Hitstop lain sedang berjalan: abaikan, supaya previousScale tidak pernah menangkap 0.05.
            if (hitstopActive) yield break;

            float previousScale = Time.timeScale;
            if (previousScale <= 0f) yield break;   // sedang pause

            hitstopActive = true;
            try
            {
                Time.timeScale = 0.05f;
                yield return new WaitForSecondsRealtime(Mathf.Min(duration, 0.08f));

                // Jangan membatalkan pause kalau pemain membuka menu saat hitstop.
                if (Time.timeScale > 0f) Time.timeScale = previousScale;
            }
            finally
            {
                // Tetap jalan walau coroutine dihentikan (pindah stage, host dinonaktifkan).
                hitstopActive = false;
            }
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

        private static IEnumerator SpriteBurstRoutine(
            RectTransform rect,
            UnityEngine.UI.Image img,
            Sprite[] frames,
            float frameDuration,
            bool pulseScale,
            Color baseColor,
            float signX)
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
                    if (pulseScale)
                    {
                        float s = Mathf.Lerp(0.85f, 1.15f, (i + t) / count);
                        rect.localScale = new Vector3(signX * s, s, 1f);
                    }
                    if (isLast) img.color = new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * (1f - t));
                    yield return null;
                }
            }

            if (rect != null) Object.Destroy(rect.gameObject);
        }

        private static IEnumerator RisingSpriteRoutine(
            RectTransform parent,
            Sprite sprite,
            Vector2 startPos,
            Vector2 size,
            float risePixels,
            float duration,
            float delay,
            Color baseColor)
        {
            float wait = 0f;
            while (wait < delay && parent != null)
            {
                wait += Time.deltaTime;
                yield return null;
            }

            if (parent == null) yield break;

            UnityEngine.UI.Image img = CreateVfxImage(parent, "HealVfx", startPos, size, sprite);
            RectTransform rect = img.rectTransform;
            Vector2 endPos = startPos + new Vector2(0f, risePixels);
            float lifetime = Mathf.Max(0.05f, duration);
            float elapsed = 0f;

            while (elapsed < lifetime && rect != null && img != null)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / lifetime);
                rect.anchoredPosition = Vector2.Lerp(startPos, endPos, 1f - ((1f - t) * (1f - t)));
                float alpha = t < 0.2f ? (t / 0.2f) : (t > 0.65f ? (1f - t) / 0.35f : 1f);
                img.color = new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * Mathf.Clamp01(alpha));
                yield return null;
            }

            if (rect != null) Object.Destroy(rect.gameObject);
        }

        private static IEnumerator ProjectileRoutine(
            RectTransform parent,
            Sprite sprite,
            Vector2 startPos,
            Vector2 endPos,
            float duration,
            float delay,
            float waveAmp,
            float waveCycles,
            Vector2 size,
            Color baseTint,
            bool flipX)
        {
            float wait = 0f;
            while (wait < delay && parent != null)
            {
                wait += Time.deltaTime;
                yield return null;
            }

            if (parent == null) yield break;

            UnityEngine.UI.Image img = CreateVfxImage(parent, "ProjectileVfx", startPos, size, sprite);
            RectTransform rect = img.rectTransform;
            if (flipX) rect.localScale = new Vector3(-1f, 1f, 1f);

            float baseAngle = Random.Range(-10f, 10f);
            float elapsed = 0f;
            float flight = Mathf.Max(0.05f, duration);

            while (elapsed < flight && rect != null && img != null)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / flight);
                // Accelerate along trajectory so impact feels sharp at the end.
                float moveT = t * t * (1.5f - (0.5f * t));
                Vector2 pos = Vector2.Lerp(startPos, endPos, moveT);
                pos.y += Mathf.Sin(t * Mathf.PI * waveCycles) * waveAmp * (1f - (0.35f * t));
                rect.anchoredPosition = pos;
                rect.localRotation = Quaternion.Euler(0f, 0f, baseAngle + (Mathf.Cos(t * Mathf.PI * waveCycles) * 14f));

                float alpha = t < 0.15f ? (t / 0.15f) : (t > 0.8f ? (1f - t) / 0.2f : 1f);
                img.color = new Color(baseTint.r, baseTint.g, baseTint.b, baseTint.a * Mathf.Clamp01(alpha));
                yield return null;
            }

            if (rect != null) Object.Destroy(rect.gameObject);
        }

        private static IEnumerator ArcProjectileRoutine(
            RectTransform parent,
            Sprite sprite,
            Vector2 startPos,
            Vector2 endPos,
            Vector2 size,
            float duration,
            float arcHeight,
            float spinDegrees,
            System.Action onImpact)
        {
            UnityEngine.UI.Image img = CreateVfxImage(parent, "TomatoProjectile", startPos, size, sprite);
            RectTransform rect = img.rectTransform;
            float flight = Mathf.Max(0.05f, duration);
            float elapsed = 0f;

            while (elapsed < flight && rect != null)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / flight);
                Vector2 pos = Vector2.Lerp(startPos, endPos, t);
                pos.y += 4f * t * (1f - t) * arcHeight;
                rect.anchoredPosition = pos;
                rect.localRotation = Quaternion.Euler(0f, 0f, spinDegrees * t);
                yield return null;
            }

            if (rect != null) Object.Destroy(rect.gameObject);
            onImpact?.Invoke();
        }

        private static UnityEngine.UI.Image CreateVfxImage(
            RectTransform parent,
            string name,
            Vector2 anchoredPosition,
            Vector2 size,
            Sprite sprite = null)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;

            UnityEngine.UI.Image img = go.GetComponent<UnityEngine.UI.Image>();
            img.sprite = sprite;
            img.preserveAspect = Mathf.Approximately(size.x, size.y);
            img.raycastTarget = false;
            return img;
        }
    }
}
