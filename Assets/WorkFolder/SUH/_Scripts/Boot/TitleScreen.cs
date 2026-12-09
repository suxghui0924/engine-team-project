using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;

namespace WorkFolder.SUH._Scripts.Boot
{
    public sealed class TitleScreen : MonoBehaviour
    {
        [SerializeField] private TMP_Text promptText;
        [SerializeField] private float pulseSpeed = 2.6f;
        [SerializeField] private float lingerTime = 1.2f;
        [SerializeField] private float promptDelay = 0.8f;
        [SerializeField] private float promptFade = 0.6f;
        [SerializeField] private Color pressColor = new(0.18f, 0.61f, 0.85f, 1f);

        private PanelFader _panel;

        private void Awake() => _panel = GetComponent<PanelFader>();

        public async UniTask Linger(CancellationToken token)
        {
            promptText.gameObject.SetActive(false);
            await _panel.Show(token);
            await UniTask.Delay(TimeSpan.FromSeconds(lingerTime), true, cancellationToken: token);
            _panel.CutOut();
        }

        public async UniTask WaitAnyButton(CancellationToken token)
        {
            promptText.gameObject.SetActive(true);
            SetPromptAlpha(0f);
            await _panel.Show(token);

            float start = Time.unscaledTime;
            UniTaskCompletionSource pressed = new();
            using (InputSystem.onAnyButtonPress.CallOnce(_ => pressed.TrySetResult()))
            {
                while (!pressed.Task.Status.IsCompleted())
                {
                    float fade = Mathf.Clamp01((Time.unscaledTime - start - promptDelay) / promptFade);
                    float pulse = Mathf.Lerp(0.65f, 1f, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * pulseSpeed));
                    SetPromptAlpha(fade * pulse);
                    await UniTask.Yield(token);
                }
            }

            promptText.color = pressColor;
            await UniTask.Delay(TimeSpan.FromSeconds(0.15), true, cancellationToken: token);
            _panel.CutOut();
        }

        private void SetPromptAlpha(float alpha)
        {
            Color color = promptText.color;
            color.a = alpha;
            promptText.color = color;
        }
    }
}
