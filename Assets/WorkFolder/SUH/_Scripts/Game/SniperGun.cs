using UnityEngine;

namespace WorkFolder.SUH._Scripts.Game
{
    internal sealed class SniperGun
    {
        private enum State
        {
            Ready,
            Track,
            Hold,
            Cool
        }

        private const float Range = 14f * LevelMap.Tile;
        private const float TrackTime = .9f;
        private const float HoldTime = .3f;
        private const float Cooldown = 1.2f;
        private readonly SpriteRenderer _render;
        private readonly LevelShots _shots;
        private readonly LineRenderer _line;
        private State _state;
        private Vector2 _dir;
        private float _timer;

        public int Frame { get; private set; }

        public SniperGun(SpriteRenderer render, LevelShots shots)
        {
            _render = render;
            _shots = shots;
            _line = render.gameObject.AddComponent<LineRenderer>();
            _line.sharedMaterial = render.sharedMaterial;
            _line.useWorldSpace = true;
            _line.positionCount = 2;
            _line.startWidth = _line.endWidth = .03f;
            _line.startColor = _line.endColor = new Color32(198, 28, 74, 153);
            _line.sortingLayerID = render.sortingLayerID;
            _line.sortingOrder = render.sortingOrder - 1;
            Reset();
        }

        public void Reset()
        {
            _state = State.Ready;
            _line.enabled = false;
            Frame = -1;
        }

        public void Step(float delta, Vector2 player, bool active)
        {
            Vector2 pos = _render.transform.position;
            Frame = -1;
            _timer -= delta;
            if (_state == State.Cool && _timer <= 0f)
                _state = State.Ready;

            if (_state == State.Ready)
            {
                if (!active || (pos - player).sqrMagnitude > Range * Range || !_shots.Visible(pos, player))
                    return;

                _state = State.Track;
                _timer = TrackTime;
                _line.enabled = true;
            }

            if (_state == State.Track)
            {
                _dir = (player - pos).normalized;
                _line.SetPosition(0, pos);
                _line.SetPosition(1, player);
                if (_timer <= 0f)
                {
                    _timer = HoldTime;
                    _state = State.Hold;
                }
                return;
            }

            if (_state != State.Hold)
                return;

            _line.enabled = FoeFrames.Blink((HoldTime - _timer) / .05f) == 0;
            if (_timer > 0f)
                return;

            _shots.Fire(pos, _dir, false, 3f);
            _line.enabled = false;
            _state = State.Cool;
            _timer = Cooldown;
            Frame = 4;
        }
    }
}
