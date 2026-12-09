using System.Collections.Generic;
using UnityEngine;

namespace WorkFolder.SUH._Scripts.Game
{
    internal sealed class LevelTraps
    {
        private enum Kind { OneWay, Once, Timed }

        private sealed class Wall
        {
            public Kind Kind;
            public SpriteRenderer Render;
            public SpriteRenderer Echo;
            public Vector2 Pos;
            public Vector2 Half;
            public Vector2 EchoPos;
            public Vector2 EchoHalf;
            public Vector2 Dir;
            public float Open;
            public float Period;
            public float Phase;
            public float Clock;
            public bool Live = true;
            public bool Moved;
        }

        private sealed class Laser
        {
            public SpriteRenderer Beam;
            public Vector2 Pos;
            public Vector2 Dir;
            public float Length;
            public float Off;
            public float Period;
            public float Phase;
            public float Clock;
            public bool Live;
        }

        private const float SlowSpeed = .45f;
        private const float WarnTime = .4f;
        private const float BeamHalf = .055f;
        private const float WarnHalf = .016f;
        private static readonly Color Grey = new(.55f, .55f, .55f, 1f);
        private static readonly Color Hint = new(.55f, .55f, .55f, .35f);
        private static readonly Color Water = new(24f / 255f, 148f / 255f, 146f / 255f, .25f);
        private static readonly Color Hot = new Color32(255, 97, 24, 255);
        private static readonly Color Warning = new Color32(255, 166, 57, 100);

        private readonly List<Wall> _walls = new();
        private readonly List<Laser> _lasers = new();
        private readonly List<Rect> _fields = new();
        private readonly List<SpriteRenderer> _placed = new();
        private readonly LevelGimmicks _gimmicks;
        private readonly LevelRunner _level;
        private readonly LevelLight _lights;
        private readonly FoeSheets _sheets;
        private readonly Sprite _block;
        private readonly Sprite _fake;
        private readonly Sprite _door;
        private readonly Sprite _white;
        private LevelMap _map;
        private Vector2 _origin;
        private int _fieldOrder;

        public LevelTraps(LevelGimmicks gimmicks, LevelRunner level, LevelLight lights, FoeSheets sheets,
            Sprite block, Sprite fake, Sprite door, Sprite white)
        {
            _gimmicks = gimmicks;
            _level = level;
            _lights = lights;
            _sheets = sheets;
            _block = block;
            _fake = fake;
            _door = door;
            _white = white;
        }

        public void Bind(LevelMap map, Vector2 origin, int mapOrder)
        {
            _map = map;
            _origin = origin;
            _fieldOrder = mapOrder - 1;
        }

        public void Place(LevelSpawn spawn)
        {
            Vector2 pos = _level.World(spawn.Pos);
            switch (spawn.Token)
            {
                case "OW": PlaceOneWay(spawn, pos); break;
                case "OC": PlaceOnce(spawn, pos); break;
                case "SF": PlaceField(spawn, pos); break;
                case "LZ": PlaceLaser(spawn, pos); break;
                case "TD": PlaceDoor(spawn, pos); break;
            }
        }

        public bool Blocked(Vector2 pos, float radius, Vector2 heading, Vector2 from)
        {
            foreach (Wall wall in _walls)
            {
                if (!wall.Live)
                    continue;
                if (wall.Kind == Kind.OneWay && heading != Vector2.zero &&
                    (Vector2.Dot(heading, wall.Dir) > .00001f || LevelGround.Touches(from, radius, wall.Pos, wall.Half)))
                    continue;

                Vector2 center = wall.Moved ? wall.EchoPos : wall.Pos;
                Vector2 half = wall.Moved ? wall.EchoHalf : wall.Half;
                if (LevelGround.Touches(pos, radius, center, half))
                    return true;
            }
            return false;
        }

        public void Bounce(Vector2 pos, float radius)
        {
            foreach (Wall wall in _walls)
                if (wall.Kind == Kind.Once && !wall.Moved && LevelGround.Touches(pos, radius, wall.Pos, wall.Half))
                    MoveWall(wall, true);
        }

        public float SpeedAt(Vector2 pos)
        {
            foreach (Rect field in _fields)
                if (field.Contains(pos))
                    return SlowSpeed;

            return 1f;
        }

        public bool Lethal(Vector2 pos, float radius)
        {
            foreach (Laser laser in _lasers)
            {
                if (!laser.Live)
                    continue;

                Vector2 gap = pos - laser.Pos;
                float half = laser.Length * .5f;
                Vector2 at = new(Vector2.Dot(gap, laser.Dir) - half, laser.Dir.x * gap.y - laser.Dir.y * gap.x);
                if (LevelGround.Touches(at, radius, Vector2.zero, new Vector2(half, BeamHalf)))
                    return true;
            }
            return false;
        }

        public void Step(float delta, Vector2 pos, float radius)
        {
            foreach (Laser laser in _lasers)
            {
                laser.Clock = Mathf.Repeat(laser.Clock + delta, laser.Period);
                ShowLaser(laser);
            }
            foreach (Wall wall in _walls)
            {
                if (wall.Kind != Kind.Timed)
                    continue;

                wall.Clock = Mathf.Repeat(wall.Clock + delta, wall.Period);
                UpdateDoor(wall, pos, radius);
            }
        }

        public void Reset(Vector2 pos, float radius)
        {
            foreach (Laser laser in _lasers)
            {
                laser.Clock = laser.Phase;
                ShowLaser(laser);
            }
            foreach (Wall wall in _walls)
            {
                switch (wall.Kind)
                {
                    case Kind.Once: MoveWall(wall, false); break;
                    case Kind.Timed:
                        wall.Clock = wall.Phase;
                        UpdateDoor(wall, pos, radius);
                        break;
                }
            }
        }

        public void Clear()
        {
            foreach (SpriteRenderer mark in _placed)
            {
                mark.gameObject.SetActive(false);
                Object.Destroy(mark.gameObject);
            }
            _placed.Clear();
            _walls.Clear();
            _lasers.Clear();
            _fields.Clear();
        }

        private void PlaceOneWay(LevelSpawn spawn, Vector2 pos)
        {
            Vector2 size = spawn.Pair(3) * LevelMap.Tile;
            float angle = spawn.Number(5);
            SpriteRenderer render = Block(_block, pos, size, LevelGimmicks.Blue);
            _walls.Add(new Wall { Kind = Kind.OneWay, Render = render, Pos = pos, Half = size * .5f, Dir = Direction(angle) });
            _lights.Cast(render);

            bool wide = size.x >= size.y;
            Vector2 axis = wide ? Vector2.right : Vector2.up;
            float span = wide ? size.x : size.y;
            int count = Mathf.Max(1, Mathf.FloorToInt(span / LevelMap.Tile));
            float width = Mathf.Min(LevelMap.Tile, Mathf.Min(size.x, size.y)) * .7f;
            for (int i = 0; i < count; i++)
            {
                Vector2 at = pos + axis * (span * ((i + .5f) / count - .5f));
                SpriteRenderer arrow = Mark(_sheets.ArrowSprite, at, new Vector2(width, width), Color.white);
                arrow.transform.rotation = Quaternion.Euler(0f, 0f, angle);
                arrow.sortingOrder = render.sortingOrder + 1;
            }
        }

        private void PlaceOnce(LevelSpawn spawn, Vector2 pos)
        {
            Vector2 size = spawn.Pair(3) * LevelMap.Tile;
            Vector2 echoPos = _level.World(spawn.Pair(5));
            Vector2 echoSize = spawn.Pair(7) * LevelMap.Tile;
            SpriteRenderer render = Block(_fake, pos, size, Grey);
            SpriteRenderer echo = Block(_fake, echoPos, echoSize, Hint);
            _walls.Add(new Wall { Kind = Kind.Once, Render = render, Echo = echo, Pos = pos, Half = size * .5f,
                EchoPos = echoPos, EchoHalf = echoSize * .5f });
            _lights.Cast(render);
        }

        private void PlaceField(LevelSpawn spawn, Vector2 pos)
        {
            Vector2 size = spawn.Pair(3) * LevelMap.Tile;
            _fields.Add(new Rect(pos - size * .5f, size));
            Mark(_white, pos, size, Water).sortingOrder = _fieldOrder;
        }

        private void PlaceLaser(LevelSpawn spawn, Vector2 pos)
        {
            float angle = spawn.Number(4);
            Vector2 dir = Direction(angle);
            float length = BeamLength(pos, dir, spawn.Number(3));
            float off = Mathf.Max(0f, spawn.Number(6));
            float period = off + WarnTime + Mathf.Max(0f, spawn.Number(5));
            float phase = Mathf.Repeat(spawn.Number(7), period);
            SpriteRenderer emitter = Mark(_sheets.LaserSprite, pos, Vector2.one * LevelMap.Tile, Color.white);
            emitter.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            _lights.Cast(emitter);

            SpriteRenderer beam = Mark(_white, pos + dir * (length * .5f), new Vector2(length, BeamHalf * 2f), Hot);
            beam.transform.rotation = emitter.transform.rotation;
            Laser laser = new() { Beam = beam, Pos = pos, Dir = dir, Length = length, Off = off,
                Period = period, Phase = phase, Clock = phase };
            _lasers.Add(laser);
            ShowLaser(laser);
        }

        private void PlaceDoor(LevelSpawn spawn, Vector2 pos)
        {
            Vector2 size = spawn.Pair(3) * LevelMap.Tile;
            float open = Mathf.Max(0f, spawn.Number(5));
            float period = Mathf.Max(.001f, open + Mathf.Max(0f, spawn.Number(6)));
            float phase = Mathf.Repeat(spawn.Number(7), period);
            SpriteRenderer render = Block(_door, pos, size, Color.white);
            Wall wall = new() { Kind = Kind.Timed, Render = render, Pos = pos, Half = size * .5f,
                Open = open, Period = period, Phase = phase, Clock = phase };
            _walls.Add(wall);
            _lights.Cast(render);
            UpdateDoor(wall, _level.Spawn, LevelGimmicks.BallHalf);
        }

        private void UpdateDoor(Wall wall, Vector2 pos, float radius)
        {
            bool closed = wall.Clock >= wall.Open;
            if (closed == wall.Live || closed && LevelGround.Touches(pos, radius, wall.Pos, wall.Half))
                return;

            wall.Live = closed;
            wall.Render.gameObject.SetActive(closed);
            _lights.Cast(wall.Render, closed);
            _level.Ground.Changed();
        }

        private void MoveWall(Wall wall, bool moved)
        {
            if (wall.Moved == moved)
                return;

            wall.Moved = moved;
            wall.Render.gameObject.SetActive(!moved);
            wall.Echo.color = moved ? Grey : Hint;
            _lights.Cast(wall.Render, !moved);
            _lights.Cast(wall.Echo, moved);
            _level.Ground.Changed();
        }

        private static void ShowLaser(Laser laser)
        {
            float age = laser.Clock - laser.Off;
            laser.Live = laser.Length > 0f && age >= WarnTime;
            bool flash = age >= 0f && ((int)(age * 30f) & 1) == 0;
            laser.Beam.enabled = laser.Length > 0f && (laser.Live || flash);
            laser.Beam.color = laser.Live ? Hot : Warning;
            Vector3 scale = laser.Beam.transform.localScale;
            scale.y = (laser.Live ? BeamHalf : WarnHalf) * 2f / laser.Beam.sprite.bounds.size.y;
            laser.Beam.transform.localScale = scale;
        }

        private float BeamLength(Vector2 pos, Vector2 dir, float length)
        {
            Vector2 tile = (pos - _origin) / LevelMap.Tile;
            tile.y = -tile.y;
            dir.y = -dir.y;
            int x = Mathf.FloorToInt(tile.x);
            int y = Mathf.FloorToInt(tile.y);
            int sx = dir.x > 0f ? 1 : -1;
            int sy = dir.y > 0f ? 1 : -1;
            float dx = Mathf.Abs(dir.x) < .00001f ? float.PositiveInfinity : 1f / Mathf.Abs(dir.x);
            float dy = Mathf.Abs(dir.y) < .00001f ? float.PositiveInfinity : 1f / Mathf.Abs(dir.y);
            float tx = float.IsInfinity(dx) ? dx : (sx > 0 ? x + 1f - tile.x : tile.x - x) * dx;
            float ty = float.IsInfinity(dy) ? dy : (sy > 0 ? y + 1f - tile.y : tile.y - y) * dy;
            float travel = 0f;

            while (travel < length && !_map.Solid(x, y))
            {
                travel = Mathf.Min(tx, ty);
                if (tx == travel)
                {
                    x += sx;
                    tx += dx;
                }
                if (ty == travel)
                {
                    y += sy;
                    ty += dy;
                }
            }
            return Mathf.Min(travel, length) * LevelMap.Tile;
        }

        private SpriteRenderer Block(Sprite sprite, Vector2 pos, Vector2 size, Color tint)
        {
            SpriteRenderer mark = Mark(sprite, pos, sprite.bounds.size, tint);
            mark.drawMode = SpriteDrawMode.Tiled;
            mark.size = size;
            return mark;
        }

        private SpriteRenderer Mark(Sprite sprite, Vector2 pos, Vector2 size, Color tint)
        {
            SpriteRenderer mark = _gimmicks.Mark(sprite, pos, tint);
            Vector2 units = sprite.bounds.size;
            mark.transform.localScale = new Vector3(size.x / units.x, size.y / units.y, 1f);
            _placed.Add(mark);
            return mark;
        }

        private static Vector2 Direction(float angle)
        {
            float rad = angle * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
        }
    }
}
