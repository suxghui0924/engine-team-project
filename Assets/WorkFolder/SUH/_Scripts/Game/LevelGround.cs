using System.Collections.Generic;
using UnityEngine;

namespace WorkFolder.SUH._Scripts.Game
{
    internal sealed class LevelGround
    {
        private sealed class Gear
        {
            public Transform Mark;
            public float Reach;
        }

        private const float StepSize = .08f;

        private readonly List<Gear> _gears = new();
        private readonly LevelMap _map;
        private readonly Vector2 _origin;
        private readonly List<LevelRunner.Wall> _walls;
        private readonly LevelGimmicks _gimmicks;

        public int GearCount => _gears.Count;

        public int Revision { get; private set; }

        public LevelGround(LevelMap map, Vector2 origin, List<LevelRunner.Wall> walls, LevelGimmicks gimmicks)
        {
            _map = map;
            _origin = origin;
            _walls = walls;
            _gimmicks = gimmicks;
        }

        public void Changed() => Revision++;

        public void AddGear(Transform mark, float reach) => _gears.Add(new Gear { Mark = mark, Reach = reach });

        public bool Sawed(Vector2 pos, float radius)
        {
            foreach (Gear gear in _gears)
            {
                float reach = radius + gear.Reach;
                if (gear.Mark.gameObject.activeSelf && ((Vector2)gear.Mark.position - pos).sqrMagnitude < reach * reach)
                    return true;
            }
            return false;
        }

        public void ResetGears()
        {
            foreach (Gear gear in _gears)
                gear.Mark.gameObject.SetActive(true);
        }

        public bool Blocked(Vector2 pos, float radius, bool charge = false)
        {
            if (TileWall(pos, radius) || _gimmicks.Blocked(pos, radius))
                return true;

            foreach (LevelRunner.Wall wall in _walls)
            {
                if (!wall.Live || !Touches(pos, radius, wall.Pos, wall.Half))
                    continue;

                if (charge && !wall.Door && wall.Hp > 0)
                    Remove(wall);

                return true;
            }

            return false;
        }

        public void Blast(Vector2 pos, float radius)
        {
            foreach (LevelRunner.Wall wall in _walls)
            {
                if (wall.Live && !wall.Door && Touches(pos, radius, wall.Pos, wall.Half))
                    Remove(wall);
            }

            foreach (Gear gear in _gears)
            {
                float reach = radius + gear.Reach;
                if (((Vector2)gear.Mark.position - pos).sqrMagnitude <= reach * reach)
                    gear.Mark.gameObject.SetActive(false);
            }
        }

        public float Limit(Vector2 home, float end, float radius)
        {
            float x = home.x;
            while (x != end)
            {
                float next = Mathf.MoveTowards(x, end, StepSize);
                if (Blocked(new Vector2(next, home.y), radius))
                    break;

                x = next;
            }

            return x;
        }

        public static bool Touches(Vector2 pos, float radius, Vector2 center, Vector2 half)
        {
            Vector2 gap = pos - center;
            float dx = Mathf.Max(Mathf.Abs(gap.x) - half.x, 0f);
            float dy = Mathf.Max(Mathf.Abs(gap.y) - half.y, 0f);
            return dx * dx + dy * dy < radius * radius;
        }

        private void Remove(LevelRunner.Wall wall)
        {
            wall.Live = false;
            wall.Mark.gameObject.SetActive(false);
            Changed();
        }

        private bool TileWall(Vector2 pos, float radius)
        {
            const float tile = LevelMap.Tile;
            int left = Mathf.FloorToInt((pos.x - radius - _origin.x) / tile);
            int right = Mathf.FloorToInt((pos.x + radius - _origin.x) / tile);
            int top = Mathf.FloorToInt((_origin.y - pos.y - radius) / tile);
            int bottom = Mathf.FloorToInt((_origin.y - pos.y + radius) / tile);
            Vector2 half = Vector2.one * (.5f * tile);
            for (int y = top; y <= bottom; y++)
            {
                for (int x = left; x <= right; x++)
                {
                    Vector2 center = _origin + new Vector2(x + .5f, -y - .5f) * tile;
                    if (_map.Solid(x, y) && Touches(pos, radius, center, half))
                        return true;
                }
            }

            return false;
        }
    }
}
