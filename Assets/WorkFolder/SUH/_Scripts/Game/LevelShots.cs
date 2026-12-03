using System.Collections.Generic;
using UnityEngine;

namespace WorkFolder.SUH._Scripts.Game
{
    internal sealed class LevelShots
    {
        private sealed class Shot
        {
            public SpriteRenderer Mark;
            public Vector2 Velocity;
            public bool Friendly;
        }

        private const float Speed = 5f * LevelMap.Tile;
        private const float Radius = .09f;
        private const float StepSize = .06f;

        private readonly List<Shot> _shots = new();
        private readonly SpriteRenderer _marker;
        private readonly Sprite _sprite;
        private readonly LevelRunner _level;

        public LevelShots(SpriteRenderer marker, Sprite sprite, LevelRunner level)
        {
            _marker = marker;
            _sprite = sprite;
            _level = level;
        }

        public void Fire(Vector2 pos, Vector2 dir, bool friendly, float speedMul = 1f)
        {
            Vector2 size = _sprite.bounds.size;
            SpriteRenderer mark = Object.Instantiate(_marker, _level.transform);
            mark.sprite = _sprite;
            mark.color = Color.white;
            mark.sortingOrder = _marker.sortingOrder + 1;
            mark.transform.position = pos;
            mark.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            mark.transform.localScale = Vector3.one * (Radius * 2f / Mathf.Max(size.x, size.y));
            mark.gameObject.SetActive(true);
            _shots.Add(new Shot { Mark = mark, Velocity = dir * (Speed * speedMul), Friendly = friendly });
        }

        public bool Visible(Vector2 from, Vector2 to)
        {
            Vector2 span = to - from;
            int count = Mathf.CeilToInt(span.magnitude / StepSize);
            for (int i = 1; i <= count; i++)
            {
                if (_level.ShotWall(from + span * ((float)i / count), Radius, false))
                    return false;
            }

            return true;
        }

        public bool Step(float delta, Vector2 player, float radius, bool vulnerable)
        {
            bool hit = false;
            float reach = Radius + radius;
            for (int i = _shots.Count - 1; i >= 0; i--)
            {
                Shot shot = _shots[i];
                if (!Advance(shot, delta, player, reach * reach, vulnerable && !hit, out bool hurt))
                    continue;

                hit |= hurt;
                Remove(shot);
                _shots.RemoveAt(i);
            }

            return hit;
        }

        public void Clear()
        {
            foreach (Shot shot in _shots)
                Remove(shot);

            _shots.Clear();
        }

        private bool Advance(Shot shot, float delta, Vector2 player, float reach, bool vulnerable, out bool hurt)
        {
            hurt = false;
            Vector2 pos = shot.Mark.transform.position;
            Vector2 span = shot.Velocity * delta;
            int count = Mathf.CeilToInt(span.magnitude / StepSize);
            Vector2 step = span / Mathf.Max(count, 1);
            for (int i = 0; i <= count; i++)
            {
                Vector2 next = i == 0 ? pos : pos + step;
                _level.Gimmicks.Warp(ref next);
                _level.Gimmicks.Press(next, Radius);
                pos = next;
                if (_level.ShotWall(next, Radius, shot.Friendly) ||
                    (shot.Friendly && _level.Foes.Knock(next, shot.Velocity, Radius, true)))
                {
                    _level.BreakBody(next);
                    return true;
                }

                if (!shot.Friendly && vulnerable && (next - player).sqrMagnitude <= reach)
                {
                    hurt = true;
                    return true;
                }
            }

            shot.Mark.transform.position = pos;
            return false;
        }

        private static void Remove(Shot shot)
        {
            shot.Mark.gameObject.SetActive(false);
            Object.Destroy(shot.Mark.gameObject);
        }
    }
}
