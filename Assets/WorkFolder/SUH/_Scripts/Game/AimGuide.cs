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
        private const float SnapTime = .1f;
        private const float SnapScale = 1.6f;
        private const float SnapAngle = 45f;

        private static readonly Color PinkDot = new(1f, .45f, .7f, 1f);
        private static readonly Color WhiteDot = new(1f, .85f, .92f, 1f);

        [SerializeField] private SpriteRenderer ring;
        [SerializeField] private SpriteRenderer bracket;
        [SerializeField] private SpriteRenderer dotPrefab;
        [SerializeField] private float bracketSize = 1.5f;

        private SpriteRenderer[] _dots;
        private float _landTime = -1f;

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

        private void LateUpdate()
        {
            if (_landTime < 0f)
                return;

            float elapsed = Time.time - _landTime;
            if (elapsed <= 0f)
                return;

            if (ring.gameObject.activeSelf)
            {
                ring.gameObject.SetActive(false);
                SetDots(Vector2.zero, Vector2.right, 0f);
            }

            float rate = Mathf.Clamp01(elapsed / SnapTime);
            if (bracket.gameObject.activeSelf)
                SetBracket(Mathf.Lerp(SnapScale, 1f, rate), Mathf.Lerp(SnapAngle, 0f, rate));

            if (rate >= 1f)
                _landTime = -1f;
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
            SetBracket(1f, 0f);

            SetDots(origin, dir, length);
        }

        public void Throw(Vector2 origin, Vector2 dir, float length, float rate, bool locked, Vector2 lockPos)
        {
            ring.gameObject.SetActive(true);
            ring.transform.position = origin;
            SetRing(Mathf.Lerp(RingBright, 0f, rate));
            SetDots(origin, dir, length * Mathf.Clamp01(rate));

            bool landed = rate >= 1f;
            bracket.gameObject.SetActive(locked && landed);
            if (!landed)
                return;

            _landTime = Time.time;
            if (!locked)
                return;

            bracket.transform.position = lockPos;
            SetBracket(SnapScale, SnapAngle);
        }

        public void Follow(Vector2 pos) => bracket.transform.position = pos;

        public void Hide()
        {
            _landTime = -1f;
            ring.gameObject.SetActive(false);
            bracket.gameObject.SetActive(false);
            SetDots(Vector2.zero, Vector2.right, 0f);
        }

        private void SetBracket(float scale, float angle)
        {
            bracket.transform.localScale = Vector3.one * (bracketSize * scale);
            bracket.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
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
