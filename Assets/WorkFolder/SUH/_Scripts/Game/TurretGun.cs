using UnityEngine;

namespace WorkFolder.SUH._Scripts.Game
{
    internal sealed class TurretGun
    {
        private const float Range = 9f * LevelMap.Tile;
        private const float WarnTime = .3f;
        private const float BlinkTime = .05f;
        private const float Cooldown = .4f;

        private readonly SpriteRenderer _render;
        private readonly LevelShots _shots;
        private readonly float _interval;
        private Vector2 _dir;
        private float _timer;
        private float _readyAt;

        public int WarningFrame { get; private set; }

        public TurretGun(SpriteRenderer render, LevelShots shots, float interval)
        {
            _render = render;
            _shots = shots;
            _interval = Mathf.Max(WarnTime, interval);
            Reset();
        }

        public void Reset()
        {
            _dir = Vector2.right;
            _timer = _interval;
            _readyAt = 0f;
            WarningFrame = -1;
            _render.color = Color.white;
        }

        public void Step(Vector2 player, float delta, bool active)
        {
            Vector2 pos = _render.transform.position;
            if (active)
                Aim(player - pos);

            _timer -= delta;
            bool visible = active && (player - pos).sqrMagnitude <= Range * Range && _shots.Visible(pos, player);
            if (!visible)
            {
                _timer = Mathf.Max(_timer, WarnTime);
                WarningFrame = -1;
                return;
            }

            if (_timer <= 0f)
            {
                _shots.Fire(pos, _dir, false);
                _timer = _interval;
            }

            WarningFrame = _timer <= WarnTime ? FoeFrames.Blink((WarnTime - _timer) / BlinkTime) : -1;
        }

        public void Control(Vector2 mouse, bool fire)
        {
            Vector2 pos = _render.transform.position;
            Aim(mouse - pos);
            _render.color = Color.white;
            if (!fire || Time.time < _readyAt)
                return;

            _shots.Fire(pos, _dir, true);
            _readyAt = Time.time + Cooldown;
        }

        private void Aim(Vector2 dir)
        {
            if (dir.sqrMagnitude <= .0001f)
                return;

            _dir = dir.normalized;
            _render.flipX = _dir.x < 0f;
            _render.transform.rotation = BallPose.Turn(_dir);
        }
    }
}
