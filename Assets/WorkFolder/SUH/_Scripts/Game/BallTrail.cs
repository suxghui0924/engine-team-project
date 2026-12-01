using UnityEngine;

namespace WorkFolder.SUH._Scripts.Game
{
    public sealed class BallTrail : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer dotPrefab;
        [SerializeField] private PlayerBall ball;
        [SerializeField] private int dotCount = 90;
        [SerializeField] private float dotLife = .5f;
        [SerializeField] private float emitGap = .012f;
        [SerializeField] private float cell = .07f;
        [SerializeField] private float dotSize = .06f;
        [SerializeField] private float spread = .16f;
        [SerializeField] private Vector2 offset;
        [SerializeField] private Vector2 drift;

        private SpriteRenderer[] _dots;
        private float[] _ages;
        private float _timer;
        private int _next;

        public bool Emitting { get; set; }

        private void Awake()
        {
            _dots = new SpriteRenderer[dotCount];
            _ages = new float[dotCount];

            for (int i = 0; i < dotCount; i++)
            {
                _dots[i] = Instantiate(dotPrefab, transform);
                _dots[i].gameObject.SetActive(false);
                _ages[i] = dotLife;
            }
        }

        private void Update()
        {
            for (int i = 0; i < dotCount; i++)
                Age(i, Time.deltaTime);

            if (!Emitting)
                return;

            _timer += Time.deltaTime;
            while (_timer >= emitGap)
            {
                _timer -= emitGap;
                Spawn();
            }
        }

        private void Age(int index, float delta)
        {
            if (_ages[index] >= dotLife)
                return;

            _ages[index] += delta;
            SpriteRenderer dot = _dots[index];

            if (_ages[index] >= dotLife)
            {
                dot.gameObject.SetActive(false);
                return;
            }

            float left = 1f - _ages[index] / dotLife;
            Color color = dot.color;
            color.a = left * .8f;
            dot.color = color;
            dot.transform.localScale = Vector3.one * (dotSize * ball.Zoom * (.4f + left * .6f));
            dot.transform.position += (Vector3)(drift * (ball.Zoom * delta));
        }

        private void Spawn()
        {
            float zoom = ball.Zoom;
            Vector2 pos = (Vector2)ball.transform.position + offset * zoom + Random.insideUnitCircle * (spread * zoom);

            if (cell > 0f)
            {
                pos.x = Mathf.Round(pos.x / cell) * cell;
                pos.y = Mathf.Round(pos.y / cell) * cell;
            }

            SpriteRenderer dot = _dots[_next];
            dot.transform.position = pos;
            dot.gameObject.SetActive(true);
            _ages[_next] = 0f;
            _next = (_next + 1) % dotCount;
        }
    }
}
