using UnityEngine;

namespace WorkFolder.SUH._Scripts.Game
{
    public sealed class AimGuide : MonoBehaviour
    {
        private const int DotCount = 56;
        private const float DotGap = .28f;
        private const float DotSize = .08f;
        private const float RingFaint = .3f;
        private const float RingBright = .75f;

        private static readonly Color PinkDot = new(1f, .45f, .7f, 1f);
        private static readonly Color WhiteDot = new(1f, .85f, .92f, 1f);

        [SerializeField] private SpriteRenderer ring;
        [SerializeField] private SpriteRenderer bracket;
        [SerializeField] private SpriteRenderer dotPrefab;
        [SerializeField] private float bracketSize = 1.5f;

        private SpriteRenderer[] _dots;

        private void Awake()
        {
            _dots = new SpriteRenderer[DotCount];
            for (int i = 0; i < DotCount; i++)
            {
                _dots[i] = Instantiate(dotPrefab, transform);
                _dots[i].transform.localScale = Vector3.one * DotSize;
                _dots[i].color = i % 2 == 0 ? PinkDot : WhiteDot;
            }
        }

        public void Idle(Vector2 origin, float range, bool visible)
        {
            ring.gameObject.SetActive(visible);
            ring.transform.position = origin;
            ring.transform.localScale = Vector3.one * (range * 2f);
            SetRing(RingFaint);
            bracket.gameObject.SetActive(false);
            SetDots(origin, Vector2.right, 0f);
        }

        public void Aim(Vector2 origin, float range, Vector2 dir, float length, bool locked, Vector2 lockPos)
        {
            ring.gameObject.SetActive(true);
            ring.transform.position = origin;
            ring.transform.localScale = Vector3.one * (range * 2f);
            SetRing(RingBright);

            bracket.gameObject.SetActive(locked);
            bracket.transform.position = lockPos;
            bracket.transform.localScale = Vector3.one * bracketSize;

            SetDots(origin, dir, length);
        }

        public void Hide()
        {
            ring.gameObject.SetActive(false);
            bracket.gameObject.SetActive(false);
            SetDots(Vector2.zero, Vector2.right, 0f);
        }

        private void SetRing(float alpha)
        {
            Color color = ring.color;
            color.a = alpha;
            ring.color = color;
        }

        private void SetDots(Vector2 origin, Vector2 dir, float length)
        {
            for (int i = 0; i < DotCount; i++)
            {
                float dist = DotGap * (i + 1);
                bool show = dist <= length;
                _dots[i].gameObject.SetActive(show);

                if (!show)
                    continue;

                _dots[i].transform.position = origin + dir * dist;
                Color color = _dots[i].color;
                color.a = Mathf.Lerp(1f, .25f, dist / length);
                _dots[i].color = color;
            }
        }
    }
}
