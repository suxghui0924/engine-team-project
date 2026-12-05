using UnityEngine;

namespace WorkFolder.SUH._Scripts.Game
{
    public sealed class CinemaBars : MonoBehaviour
    {
        internal const float Aspect = 4f / 3f;

        [SerializeField] private RectTransform left;
        [SerializeField] private RectTransform right;

        private Vector2Int _size;

        private void OnEnable() => Resize();

        private void OnRectTransformDimensionsChange()
        {
            if (isActiveAndEnabled)
                Resize();
        }

        private void Resize()
        {
            Vector2Int size = new(Screen.width, Screen.height);
            if (size == _size)
                return;

            _size = size;
            float edge = Mathf.Max(0f, (1f - size.y * Aspect / size.x) * .5f);
            Stretch(left, 0f, edge);
            Stretch(right, 1f - edge, 1f);
        }

        private static void Stretch(RectTransform bar, float min, float max)
        {
            bar.anchorMin = new(min, 0f);
            bar.anchorMax = new(max, 1f);
            bar.offsetMin = Vector2.zero;
            bar.offsetMax = Vector2.zero;
        }
    }
}
