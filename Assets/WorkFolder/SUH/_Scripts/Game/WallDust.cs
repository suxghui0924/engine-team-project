using UnityEngine;

namespace WorkFolder.SUH._Scripts.Game
{
    internal sealed class WallDust
    {
        private sealed class Chip
        {
            public SpriteRenderer Render;
            public Vector2 Origin;
            public Vector2 Velocity;
            public float Size;
            public float Life;
            public float Born;
        }

        private const int Capacity = 50;
        private const int HitMin = 4;
        private const int HitMax = 6;
        private const int DashMin = 8;
        private const int DashMax = 10;
        private const float Spread = 60f;
        private const float LifeMin = .18f;
        private const float LifeMax = .28f;
        private const float SpeedMin = 2f;
        private const float SpeedMax = 4f;
        private const float SizeMin = .04f;
        private const float SizeMax = .09f;

        private static readonly Color32 Tint = new(208, 204, 211, 255);

        private readonly Chip[] _chips = new Chip[Capacity];
        private readonly System.Random _rand = new();
        private readonly float _unit;
        private int _next;

        public WallDust(SpriteRenderer marker, Transform parent)
        {
            _unit = marker.sprite.bounds.size.x;
            for (int i = 0; i < _chips.Length; i++)
            {
                SpriteRenderer render = Object.Instantiate(marker, parent);
                render.color = Tint;
                render.sortingOrder = marker.sortingOrder + 1;
                render.gameObject.SetActive(false);
                _chips[i] = new() { Render = render };
            }
        }

        public void Play(Vector2 pos, Vector2 normal, bool dash)
        {
            int count = dash ? _rand.Next(DashMin, DashMax + 1) : _rand.Next(HitMin, HitMax + 1);
            float angle = Mathf.Atan2(normal.y, normal.x) * Mathf.Rad2Deg;
            for (int i = 0; i < count; i++)
            {
                Chip chip = _chips[_next];
                _next = (_next + 1) % Capacity;
                float rad = (angle + Range(-Spread, Spread)) * Mathf.Deg2Rad;
                chip.Origin = pos;
                chip.Velocity = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * Range(SpeedMin, SpeedMax);
                chip.Size = Range(SizeMin, SizeMax) / _unit;
                chip.Life = Range(LifeMin, LifeMax);
                chip.Born = Time.unscaledTime;

                Transform mark = chip.Render.transform;
                mark.position = pos;
                mark.rotation = Quaternion.Euler(0f, 0f, Range(0f, 90f));
                mark.localScale = Vector3.one * chip.Size;
                chip.Render.gameObject.SetActive(true);
            }
        }

        public void Step()
        {
            foreach (Chip chip in _chips)
            {
                if (!chip.Render.gameObject.activeSelf)
                    continue;

                float age = Time.unscaledTime - chip.Born;
                float rate = age / chip.Life;
                if (rate >= 1f)
                {
                    chip.Render.gameObject.SetActive(false);
                    continue;
                }

                Transform mark = chip.Render.transform;
                mark.position = chip.Origin + chip.Velocity * (age * (1f - .5f * rate));
                mark.localScale = Vector3.one * (chip.Size * (1f - rate));
            }
        }

        public void Clear()
        {
            foreach (Chip chip in _chips)
                chip.Render.gameObject.SetActive(false);

            _next = 0;
        }

        private float Range(float min, float max) => Mathf.Lerp(min, max, (float)_rand.NextDouble());
    }
}
