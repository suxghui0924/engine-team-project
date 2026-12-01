using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace WorkFolder.SUH._Scripts.Boot
{
    public sealed class PanelFader : MonoBehaviour
    {
        [SerializeField] private float fadeTime = .4f;

        private CanvasGroup _group;

        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            SetOpen(false);
            _group.alpha = 0f;
        }

        public async UniTask Show(CancellationToken token)
        {
            await Fade(0f, 1f, token);
            SetOpen(true);
        }

        public async UniTask Hide(CancellationToken token)
        {
            SetOpen(false);
            await Fade(1f, 0f, token);
        }

        public void CutIn() => _group.alpha = 1f;

        public void CutOut()
        {
            SetOpen(false);
            _group.alpha = 0f;
        }

        public void SetOpen(bool open)
        {
            _group.interactable = open;
            _group.blocksRaycasts = open;
        }

        private async UniTask Fade(float from, float to, CancellationToken token)
        {
            for (float time = 0f; time < fadeTime; time += Time.unscaledDeltaTime)
            {
                _group.alpha = Mathf.Lerp(from, to, time / fadeTime);
                await UniTask.Yield(token);
            }

            _group.alpha = to;
        }
    }
}
