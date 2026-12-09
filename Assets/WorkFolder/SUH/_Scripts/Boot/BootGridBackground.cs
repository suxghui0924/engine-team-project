using UnityEngine;
using UnityEngine.UI;

namespace WorkFolder.SUH._Scripts.Boot
{
    public sealed class BootGridBackground : MonoBehaviour
    {
        [SerializeField] private RawImage gridImage;
        [SerializeField] private Vector2 scrollSpeed = new(0.018f, 0.012f);

        private void Update()
        {
            Rect bounds = gridImage.rectTransform.rect;
            if (bounds.height <= 0f)
                return;

            Rect uv = gridImage.uvRect;
            uv.position += scrollSpeed * Time.unscaledDeltaTime;
            uv.width = uv.height * bounds.width / bounds.height;
            gridImage.uvRect = uv;
        }
    }
}
