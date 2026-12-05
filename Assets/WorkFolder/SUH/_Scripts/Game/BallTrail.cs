using UnityEngine;

namespace WorkFolder.SUH._Scripts.Game
{
    public sealed class BallTrail : MonoBehaviour
    {
        [SerializeField] private Material material;
        [SerializeField] private Color color = new(.8f, .78f, .8f, .8f);
        [SerializeField] private int order = 3;
        [SerializeField] private PlayerBall ball;
        [SerializeField] private int dotCount = 90;
        [SerializeField] private float dotLife = .5f;
        [SerializeField] private float emitGap = .012f;
        [SerializeField] private float cell = .07f;
        [SerializeField] private float dotSize = .06f;
        [SerializeField] private float spread = .16f;
        [SerializeField] private Vector2 offset;
        [SerializeField] private Vector2 drift;

        private GpuParticles _dots;
        private float _timer;
        private int _next;

        public bool Emitting { get; set; }

        private void Awake()
        {
            _dots = new GpuParticles(transform, material, dotCount, order);
            _dots.SetFloat("_Life", dotLife);
            _dots.SetFloat("_Alpha", color.a);
            _dots.SetVector("_Size", new Vector4(dotSize * .5f, dotSize * .5f, 0f, 0f));
            _dots.SetVector("_Drift", drift);
            _dots.SetColor("_ColorA", color);
            _dots.SetColor("_ColorB", color);
            _dots.SetColor("_ColorC", color);
            _dots.Apply();
        }

        private void Update()
        {
            GpuParticles.Tick();

            if (!Emitting)
                return;

            _timer += Time.deltaTime;
            bool spawned = false;
            while (_timer >= emitGap)
            {
                _timer -= emitGap;
                Spawn();
                spawned = true;
            }

            if (spawned)
                _dots.Apply();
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

            _dots.Emit(_next, pos, zoom);
            _next = (_next + 1) % dotCount;
        }
    }
}
