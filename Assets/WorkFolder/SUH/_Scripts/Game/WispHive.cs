using System.Collections.Generic;
using UnityEngine;

namespace WorkFolder.SUH._Scripts.Game
{
    internal sealed class WispHive
    {
        private sealed class Wisp
        {
            public SpriteRenderer Render;
            public FoeFrames Frames;
            public float Angle;
            public float Life;
        }

        private const float Range = 12f * LevelMap.Tile;
        private const float Speed = 2.2f * LevelMap.Tile;
        private const float Radius = LevelFoes.WalkerReach * .6f;
        private readonly List<Wisp> _wisps = new();
        private readonly LevelRunner _level;
        private readonly LevelLight _lights;
        private readonly SpriteRenderer _marker;
        private readonly Sprite[] _sheet;
        private readonly Vector2 _home;
        private readonly float _interval;
        private readonly int _max;
        private float _timer;

        public WispHive(LevelRunner level, SpriteRenderer marker, Sprite[] sheet, Vector2 home, float interval, int max, LevelLight lights)
        {
            _level = level;
            _lights = lights;
            _marker = marker;
            _sheet = sheet;
            _home = home;
            _interval = interval > 0f ? interval : 2.2f;
            _max = max > 0 ? max : 3;
            _timer = _interval;
        }

        public void Step(float delta, Vector2 player, bool active)
        {
            for (int i = _wisps.Count - 1; i >= 0; i--)
            {
                if (!Advance(_wisps[i], delta, player))
                    Remove(i);
            }

            if (!active || (player - _home).sqrMagnitude > Range * Range)
                return;

            _timer = Mathf.Max(_timer - delta, 0f);
            if (_timer > 0f || _wisps.Count >= _max)
                return;

            SpriteRenderer render = Object.Instantiate(_marker, _level.transform);
            render.transform.position = _home;
            render.transform.localScale = Vector3.one * (LevelBodies.Size * .6f);
            render.color = Color.white;
            render.flipX = false;
            render.gameObject.SetActive(true);
            FoeFrames frames = new(render, _sheet, _home);
            frames.Reset(true);
            _lights.Cast(render);
            _wisps.Add(new Wisp { Render = render, Frames = frames, Angle = Bearing(player - _home), Life = 6f });
            _timer = _interval;
        }

        public bool Hit(Vector2 pos, float radius, bool remove, bool all = false)
        {
            bool hit = false;
            float reach = Radius + radius;
            for (int i = _wisps.Count - 1; i >= 0; i--)
            {
                if (((Vector2)_wisps[i].Render.transform.position - pos).sqrMagnitude > reach * reach)
                    continue;

                if (remove)
                    Remove(i);
                if (!all)
                    return true;
                hit = true;
            }
            return hit;
        }

        public void Clear()
        {
            for (int i = _wisps.Count - 1; i >= 0; i--)
                Remove(i);

            _timer = _interval;
        }

        private bool Advance(Wisp wisp, float delta, Vector2 player)
        {
            wisp.Life -= delta;
            if (wisp.Life <= 0f)
                return false;

            Vector2 pos = wisp.Render.transform.position;
            int count = Mathf.Max(1, Mathf.CeilToInt(delta * Speed / .08f));
            float step = delta / count;
            for (int i = 0; i < count; i++)
            {
                wisp.Angle = Mathf.MoveTowardsAngle(wisp.Angle, Bearing(player - pos), 120f * step);
                float rad = wisp.Angle * Mathf.Deg2Rad;
                pos += new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * (Speed * step);
                if (_level.Ground.Blocked(pos, Radius))
                    return false;
            }
            wisp.Render.transform.position = pos;
            wisp.Render.flipX = Mathf.Cos(wisp.Angle * Mathf.Deg2Rad) < 0f;
            wisp.Frames.Step(delta, true, false, -1);
            return true;
        }

        private void Remove(int index)
        {
            SpriteRenderer render = _wisps[index].Render;
            render.gameObject.SetActive(false);
            _lights.Cast(render, false);
            Object.Destroy(render.gameObject);
            _wisps.RemoveAt(index);
        }

        private static float Bearing(Vector2 dir) => Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
    }
}
