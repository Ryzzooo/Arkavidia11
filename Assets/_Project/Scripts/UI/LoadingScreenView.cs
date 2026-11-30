using System;
using System.Collections;
using TMPro;
using UnityEngine;

namespace YokaiBlast.UI
{
    public sealed class LoadingScreenView : MonoBehaviour
    {
        [SerializeField] private UnityEngine.UI.Image progressFill;
        [SerializeField] private TMP_Text statusLabel;
        [SerializeField] private UnityEngine.UI.Button clickToStartButton;
        [SerializeField] private float simulatedLoadDuration = 0.6f;

        private bool isReady;

        public event Action OnStartClicked;

        public void ConfigureReferences(UnityEngine.UI.Image fill, TMP_Text status, UnityEngine.UI.Button startButton)
        {
            progressFill = fill;
            statusLabel = status;
            clickToStartButton = startButton;
        }

        public void BeginLoading()
        {
            isReady = false;
            if (clickToStartButton != null)
            {
                clickToStartButton.onClick.RemoveAllListeners();
                clickToStartButton.onClick.AddListener(HandleStartClicked);
                clickToStartButton.interactable = false;
            }

            StopAllCoroutines();
            if (isActiveAndEnabled)
            {
                StartCoroutine(LoadRoutine());
            }
            else
            {
                MarkReady();
            }
        }

        private IEnumerator LoadRoutine()
        {
            float elapsed = 0f;
            float duration = Mathf.Max(0.1f, simulatedLoadDuration);

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                if (progressFill != null) progressFill.fillAmount = t;
                if (statusLabel != null) statusLabel.text = $"Loading... {Mathf.RoundToInt(t * 100f)}%";
                yield return null;
            }

            MarkReady();
        }

        private void MarkReady()
        {
            isReady = true;
            if (progressFill != null) progressFill.fillAmount = 1f;
            if (statusLabel != null) statusLabel.text = "Click to Start";
            if (clickToStartButton != null) clickToStartButton.interactable = true;
        }

        private void HandleStartClicked()
        {
            if (!isReady) return;
            OnStartClicked?.Invoke();
        }
    }
}
