using UnityEngine;

namespace WorkFolder.SUH._Scripts.Game
{
    internal sealed class FoePatrol
    {
        private const float Speed = 2f * LevelMap.Tile;
        private const float StepSize = .08f;

        private readonly LevelGround _ground;
        private readonly SpriteRenderer _render;
        private readonly Vector2 _limits;
        private readonly float _speed;
        private readonly float _radius;
        private float _left;
        private float _right;
        private int _dir;
        private int _revision;

        public bool Moving => _right > _left;

        public FoePatrol(LevelGround ground, SpriteRenderer render, Vector2 limits, float scale, float rate)
        {
            _ground = ground;
            _render = render;
            _limits = new Vector2(Mathf.Min(limits.x, limits.y), Mathf.Max(limits.x, limits.y));
            _radius = LevelFoes.WalkerReach * scale;
            _speed = Speed * rate;
        }

        public void Reset(Vector2 pos, int dir)
        {
            _dir = dir;
            Clip(pos);
            _render.flipX = dir < 0;
        }

        public void Step(float delta)
        {
            Vector2 pos = _render.transform.position;
            if (_revision != _ground.Revision)
                Clip(pos);

            if (!Moving)
                return;

            float distance = _speed * delta;
            while (distance > 0f)
            {
                float step = Mathf.Min(distance, StepSize);
                float end = _dir > 0 ? _right : _left;
                float x = Mathf.MoveTowards(pos.x, end, step);
                if (_ground.Blocked(new Vector2(x, pos.y), _radius))
                {
                    _dir = -_dir;
                    break;
                }

                float moved = Mathf.Abs(x - pos.x);
                pos.x = x;
                if (x == end)
                    _dir = -_dir;

                distance -= x == end ? moved : step;
            }

            _render.transform.position = pos;
            _render.flipX = _dir < 0;
        }

        private void Clip(Vector2 pos)
        {
            _left = _ground.Limit(pos, Mathf.Min(pos.x, _limits.x), _radius);
            _right = _ground.Limit(pos, Mathf.Max(pos.x, _limits.y), _radius);
            _revision = _ground.Revision;
        }
    }
}
