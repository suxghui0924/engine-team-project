using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace WorkFolder.SUH._Scripts.Boot
{
    public sealed class BackHint : MonoBehaviour
    {
        [SerializeField] private float delay = 0.45f;
        [SerializeField] private float fadeTime = 0.3f;

        private CanvasGroup _group;

        private void Awake() => _group = GetComponent<CanvasGroup>();

        public void Hide() => _group.alpha = 0f;

        public async UniTaskVoid Play(CancellationToken token)
        {
            _group.alpha = 0f;
            await UniTask.Delay(TimeSpan.FromSeconds(delay), true, cancellationToken: token);

            for (float time = 0f; time < fadeTime; time += Time.unscaledDeltaTime)
            {
                _group.alpha = time / fadeTime;
                await UniTask.Yield(token);
            }

            _group.alpha = 1f;
        }
    }
}
