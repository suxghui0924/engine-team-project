using UnityEngine;

namespace WorkFolder.SUH._Scripts.Game
{
    internal sealed class ChargerRun
    {
        private enum State
        {
            Home,
            Windup,
            Charge,
            Stun,
            Return
        }

        private const float Windup = .45f;
        private const float Stun = 1.2f;
        private const float Range = 8f * LevelMap.Tile;
        private const float Height = 1.5f * LevelMap.Tile;
        private const float StepSize = .07f;
        private readonly LevelRunner _level;
        private readonly SpriteRenderer _render;
        private readonly Vector2 _home;
        private readonly int _face;
        private Vector2 _stop;
        private State _state;
        private float _timer;
        private int _dir;

        public int Frame { get; private set; }

        public ChargerRun(LevelRunner level, SpriteRenderer render, Vector2 home, float dir)
        {
            _level = level;
            _render = render;
            _home = home;
            _face = dir < 0f ? -1 : 1;
        }

        public void Reset()
        {
            _state = State.Home;
            _dir = _face;
            Frame = -1;
            _render.flipX = _dir < 0;
        }

        public void Step(float delta, Vector2 player, bool active)
        {
            Vector2 pos = _render.transform.position;
            _level.Gimmicks.Press(pos, LevelFoes.WalkerReach);
            _timer -= delta;
            switch (_state)
            {
                case State.Home:
                    Vector2 gap = player - pos;
                    if (!active || Mathf.Abs(gap.y) > Height || gap.sqrMagnitude > Range * Range || !_level.Shots.Visible(pos, player))
                        return;
                    _dir = gap.x < 0f ? -1 : 1;
                    _render.flipX = _dir < 0;
                    _state = State.Windup;
                    _timer = Windup;
                    Frame = 0;
                    break;

                case State.Windup:
                    Frame = FoeFrames.Blink((Windup - _timer) / .06f);
                    if (_timer <= 0f)
                    {
                        _state = State.Charge;
                        Frame = -1;
                    }
                    break;

                case State.Charge:
                case State.Return:
                    Travel(pos, delta);
                    break;

                case State.Stun:
                    _render.transform.position = _stop + Vector2.right * (.025f * Mathf.Sin(_timer * 42f));
                    if (_timer > 0f)
                        return;
                    _render.transform.position = _stop;
                    _dir = _home.x < _stop.x ? -1 : 1;
                    _state = State.Return;
                    Frame = -1;
                    break;
            }
        }

        private void Travel(Vector2 pos, float delta)
        {
            bool charge = _state == State.Charge;
            float distance = delta * (charge ? 7f : 2f) * LevelMap.Tile;
            while (distance > 0f)
            {
                float step = Mathf.Min(distance, StepSize);
                float x = pos.x + _dir * step;
                if (!charge)
                    x = Mathf.Clamp(x, Mathf.Min(_stop.x, _home.x), Mathf.Max(_stop.x, _home.x));

                Vector2 next = new(x, pos.y);
                _level.Gimmicks.Press(next, LevelFoes.WalkerReach);
                if (_level.Ground.Blocked(next, LevelFoes.WalkerReach, charge))
                {
                    if (charge)
                    {
                        _state = State.Stun;
                        _timer = Stun;
                        _stop = pos;
                        Frame = 5;
                    }
                    else
                        _dir = -_dir;
                    break;
                }

                pos = next;
                if (!charge && x == _home.x)
                {
                    _state = State.Home;
                    break;
                }
                if (!charge && x == _stop.x)
                    _dir = -_dir;
                distance -= step;
            }
            _render.transform.position = pos;
            _render.flipX = _dir < 0;
        }
    }
}
