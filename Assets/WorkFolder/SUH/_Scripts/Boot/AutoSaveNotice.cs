using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

namespace WorkFolder.SUH._Scripts.Boot
{
    public sealed class AutoSaveNotice : MonoBehaviour
    {
        [SerializeField] private Image icon;
        [SerializeField] private Sprite[] frames;
        [SerializeField] private float frameRate = 12f;
        [SerializeField] private float showTime = 4.4f;

        private PanelFader _panel;

        private void Awake() => _panel = GetComponent<PanelFader>();

        public UniTask Play(CancellationToken token) => Play(showTime, token);

        public async UniTask Play(float seconds, CancellationToken token)
        {
            await _panel.Show(token);

            for (float time = 0f; time < seconds; time += Time.unscaledDeltaTime)
            {
                icon.sprite = frames[(int)(time * frameRate) % frames.Length];
                await UniTask.Yield(token);
            }

            await _panel.Hide(token);
        }
    }
}
