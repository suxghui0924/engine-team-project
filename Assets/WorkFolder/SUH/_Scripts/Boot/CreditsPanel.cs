using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using DevLib.ServiceLocator;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WorkFolder.SUH._Scripts.Boot.Interface;

namespace WorkFolder.SUH._Scripts.Boot
{
    public sealed class CreditsPanel : MonoBehaviour
    {
        [SerializeField] private TMP_Text body;
        [SerializeField] private CanvasGroup bodyGroup;
        [SerializeField] private BackHint hint;
        [SerializeField] private Button backButton;
        [SerializeField] private float holdTime = 3.2f;
        [SerializeField] private float fadeTime = 0.5f;

        private PanelFader _panel;
        private ILocalizer _localizer;
        private UniTaskCompletionSource _done;
        private string[] _blocks;

        public PanelFader Fader => _panel;

        private void Awake()
        {
            _panel = GetComponent<PanelFader>();
            _localizer = ServiceLocator.Get<ILocalizer>();
            backButton.onClick.AddListener(() => _done.TrySetResult());
        }

        public void Begin()
        {
            _blocks = _localizer.Get("credits_body").Split("\n\n");
            body.text = _blocks[0];
            bodyGroup.alpha = 1f;
            hint.Hide();
        }

        public async UniTask Wait(CancellationToken token)
        {
            _done = new();
            hint.Play(token).Forget();
            Cycle(_done, token).Forget();

            using (new BootCancelAction(() => _done.TrySetResult()))
                await _done.Task.AttachExternalCancellation(token);
        }

        private async UniTaskVoid Cycle(UniTaskCompletionSource done, CancellationToken token)
        {
            int index = 0;
            while (!done.Task.Status.IsCompleted())
            {
                await UniTask.Delay(TimeSpan.FromSeconds(holdTime), true, cancellationToken: token);
                if (done.Task.Status.IsCompleted())
                    return;

                await Fade(1f, 0f, token);
                index = (index + 1) % _blocks.Length;
                body.text = _blocks[index];
                await Fade(0f, 1f, token);
            }
        }

        private async UniTask Fade(float from, float to, CancellationToken token)
        {
            for (float time = 0f; time < fadeTime; time += Time.unscaledDeltaTime)
            {
                bodyGroup.alpha = Mathf.Lerp(from, to, time / fadeTime);
                await UniTask.Yield(token);
            }

            bodyGroup.alpha = to;
        }
    }
}
