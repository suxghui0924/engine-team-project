using UnityEngine;

namespace WorkFolder.SUH._Scripts.Game
{
    public sealed class IrisMask : MonoBehaviour
    {
        private const float HoleRatio = .984f;
        private const float Reach = 40f;

        [SerializeField] private Transform hole;
        [SerializeField] private Transform top;
        [SerializeField] private Transform bottom;
        [SerializeField] private Transform left;
        [SerializeField] private Transform right;

        public void SetSize(float diameter)
        {
            float full = diameter / HoleRatio;
            float half = full * .5f;

            hole.localScale = new(full, full, 1f);
            top.localScale = new(Reach * 3f, Reach, 1f);
            bottom.localScale = new(Reach * 3f, Reach, 1f);
            left.localScale = new(Reach, full, 1f);
            right.localScale = new(Reach, full, 1f);

            top.localPosition = new(0f, half + Reach * .5f, 0f);
            bottom.localPosition = new(0f, -half - Reach * .5f, 0f);
            left.localPosition = new(-half - Reach * .5f, 0f, 0f);
            right.localPosition = new(half + Reach * .5f, 0f, 0f);
        }
    }
}
