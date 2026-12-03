using UnityEngine;

namespace WorkFolder.SUH._Scripts.Game
{
    internal sealed class FoeFlight
    {
        private const float Wave = .3f * LevelMap.Tile;
        private const float Period = 1.2f;

        private readonly Vector2 _home;
        private readonly Vector2 _dir;
        private readonly float _length;
        private readonly float _speed;
        private readonly bool _bat;
        private Vector2 _offset;
        private float _distance;
        private float _clock;

        public FoeFlight(Vector2 home, Vector2 end, float speed, bool bat)
        {
            _home = home;
            _dir = (end - home).normalized;
            _length = Vector2.Distance(home, end);
            _speed = speed * LevelMap.Tile;
            _bat = bat;
        }

        public void Reset()
        {
            _distance = 0f;
            _clock = 0f;
            _offset = Vector2.zero;
        }

        public int Steps(float delta)
        {
            float speed = _speed + Wave * (2f * Mathf.PI / Period);
            return Mathf.Max(1, Mathf.CeilToInt(speed * delta / .12f));
        }

        public void Shift(Vector2 shift) => _offset += shift;

        public void Step(SpriteRenderer render, float delta)
        {
            if (_length <= 0f)
                return;

            _clock = Mathf.Repeat(_clock + delta, Period);
            _distance = Mathf.Repeat(_distance + _speed * delta, _length * 2f);
            Vector2 pos = _home + _offset + _dir * Mathf.PingPong(_distance, _length);
            if (_bat)
                pos += Vector2.Perpendicular(_dir) * (Wave * Mathf.Sin(_clock * (2f * Mathf.PI / Period)));

            float dx = pos.x - render.transform.position.x;
            if (_bat && Mathf.Abs(dx) > .00001f)
                render.flipX = dx < 0f;

            render.transform.position = pos;
        }
    }
}
