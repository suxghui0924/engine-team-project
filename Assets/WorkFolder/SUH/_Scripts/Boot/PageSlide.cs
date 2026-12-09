using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace WorkFolder.SUH._Scripts.Boot
{
    public static class PageSlide
    {
        private const float Duration = 0.55f;

        public static async UniTask Enter(RectTransform menu, PanelFader page, CancellationToken token)
        {
            page.CutIn();
            await Slide(menu, (RectTransform)page.transform, true, token);
            page.SetOpen(true);
        }

        public static async UniTask Exit(RectTransform menu, PanelFader page, CancellationToken token)
        {
            page.SetOpen(false);
            await Slide(menu, (RectTransform)page.transform, false, token);
            page.CutOut();
        }

        private static async UniTask Slide(RectTransform menu, RectTransform page, bool forward, CancellationToken token)
        {
            float width = ((RectTransform)menu.parent).rect.width;
            for (float time = 0f; time < Duration; time += Time.unscaledDeltaTime)
            {
                Place(menu, page, width, forward ? Ease(time / Duration) : 1f - Ease(time / Duration));
                await UniTask.Yield(token);
            }

            Place(menu, page, width, forward ? 1f : 0f);
        }

        private static void Place(RectTransform menu, RectTransform page, float width, float progress)
        {
            menu.anchoredPosition = new Vector2(-width * progress, 0f);
            page.anchoredPosition = new Vector2(width * (1f - progress), 0f);
        }

        private static float Ease(float rate) => 1f - Mathf.Pow(1f - Mathf.Clamp01(rate), 3f);
    }
}
