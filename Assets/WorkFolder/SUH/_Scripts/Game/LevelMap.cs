using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace WorkFolder.SUH._Scripts.Game
{
    public sealed class ExitRail
    {
        public ExitRail(Vector2 pos, Vector2 start, Vector2 end)
        {
            Pos = pos;
            Start = start;
            End = end;
        }

        public Vector2 Pos { get; }

        public Vector2 Start { get; }

        public Vector2 End { get; }
    }

    public sealed class Zone
    {
        public Zone(Vector2 center, Vector2 size, int mode, Vector2 pad)
        {
            Center = center;
            Size = size;
            Mode = mode;
            Pad = pad;
        }

        public Vector2 Center { get; }

        public Vector2 Size { get; }

        public int Mode { get; }

        public Vector2 Pad { get; }
    }

    public sealed class Slab
    {
        public Slab(Vector2 pos, Vector2 size, int hp, bool dash, bool fake)
        {
            Pos = pos;
            Size = size;
            Hp = hp;
            Dash = dash;
            Fake = fake;
        }

        public Vector2 Pos { get; }

        public Vector2 Size { get; }

        public int Hp { get; }

        public bool Dash { get; }

        public bool Fake { get; }
    }

    public sealed class Roamer
    {
        public Roamer(float radius, float speed, float spin, bool loop, Vector2 start, List<Vector2> path)
        {
            Radius = radius;
            Speed = speed;
            Spin = spin;
            Loop = loop;
            Start = start;
            Path = path;
        }

        public float Radius { get; }

        public float Speed { get; }

        public float Spin { get; }

        public bool Loop { get; }

        public Vector2 Start { get; }

        public List<Vector2> Path { get; }
    }

    public sealed class Patrol
    {
        public Patrol(Vector2 pos, Vector2 limits)
        {
            Pos = pos;
            Limits = limits;
        }

        public Vector2 Pos { get; }

        public Vector2 Limits { get; }
    }

    public sealed class LevelMap
    {
        public const float Tile = .5f;

        private readonly char[] _cells;

        public LevelMap(string text)
        {
            string[] lines = text.Split('\n');
            string[] size = lines[0].Split(' ');
            int.TryParse(size[0], out int width);
            int.TryParse(size[1], out int height);
            int.TryParse(lines[1], out int count);

            Width = width;
            Height = height;
            _cells = new char[width * height];

            for (int i = 0; i < count; i++)
            {
                string[] part = lines[2 + i].Trim().Split(new[] { ' ', '\t' }, System.StringSplitOptions.RemoveEmptyEntries);
                if (part.Length < 3)
                    continue;

                Vector2 point = new(ParseFloat(part[1]), ParseFloat(part[2]));

                if (part[0] == "Z")
                {
                    Zones.Add(new Zone(point, new Vector2(ParseFloat(part[3]), ParseFloat(part[4])), (int)ParseFloat(part[5]), new Vector2(ParseFloat(part[6]), ParseFloat(part[7]))));
                    continue;
                }

                if (part[0] == "B")
                {
                    Slabs.Add(new Slab(point, new Vector2(ParseFloat(part[3]), ParseFloat(part[4])), (int)ParseFloat(part[5]), part[6] == "1", part[7] == "1"));
                    continue;
                }

                if (part[0] == "D")
                {
                    Doors.Add(new Slab(point, new Vector2(ParseFloat(part[3]), ParseFloat(part[4])), 1, false, false));
                    continue;
                }

                if (part[0] == "M")
                {
                    int total = (int)ParseFloat(part[7]);
                    List<Vector2> path = new();
                    for (int k = 0; k < total; k++)
                        path.Add(new Vector2(ParseFloat(part[8 + k * 2]), ParseFloat(part[9 + k * 2])));

                    Roamers.Add(new Roamer(ParseFloat(part[1]), ParseFloat(part[2]), ParseFloat(part[3]), part[4] == "1", new Vector2(ParseFloat(part[5]), ParseFloat(part[6])), path));
                    continue;
                }

                if (part[0] == "R")
                {
                    Rails.Add(new ExitRail(point, new Vector2(ParseFloat(part[3]), ParseFloat(part[4])), new Vector2(ParseFloat(part[5]), ParseFloat(part[6]))));
                    continue;
                }

                switch (part[0])
                {
                    case "F": case "Q": case "O": case "V": case "J": case "L": case "Y": case "I":
                    case "FLIP": case "PAD": case "PORT": case "BTN": case "GATE":
                    case "RL": case "BN": case "RV": case "SW": case "AN": case "MI":
                    case "OW": case "OC": case "SF": case "LZ": case "TD": case "RP":
                        Extras.Add(new LevelSpawn(part, point));
                        break;
                    case "S": Start = point; break;
                    case "N": Entry = point; HasEntry = true; break;
                    case "E": Exits.Add(point); break;
                    case "X": Secrets.Add(point); break;
                    case "G": Gems.Add(point); break;
                    case "U": Bodies.Add(point); break;
                    case "W": Walkers.Add(new Patrol(point, new Vector2(ParseFloat(part[3]), ParseFloat(part[4])))); break;
                    case "H": Guards.Add(point); break;
                    case "A": Shields.Add(new Vector4(point.x, point.y, ParseFloat(part[3]), ParseFloat(part[4]))); break;
                    case "T": Turrets.Add(new Vector3(point.x, point.y, ParseFloat(part[3]))); break;
                    case "C": Checks.Add(point); break;
                    case "K": Keys.Add(point); break;
                    case "P": Gears.Add(new Vector3(point.x, point.y, ParseFloat(part[3]))); break;
                }
            }

            for (int y = 0; y < height; y++)
            {
                string row = lines[2 + count + y];
                for (int x = 0; x < width; x++)
                {
                    _cells[y * width + x] = row[x];
                    if (row[x] == 'x')
                        Spikes.Add(new Vector2(x + .5f, y + .5f));
                }
            }
        }

        internal List<LevelSpawn> Extras { get; } = new();

        public int Width { get; }

        public int Height { get; }

        public Vector2 Start { get; }

        public Vector2 Entry { get; }

        public bool HasEntry { get; }

        public List<ExitRail> Rails { get; } = new();

        public List<Vector2> Exits { get; } = new();

        public List<Vector2> Secrets { get; } = new();

        public List<Vector2> Gems { get; } = new();

        public List<Vector2> Bodies { get; } = new();

        public List<Patrol> Walkers { get; } = new();

        public List<Vector2> Guards { get; } = new();

        public List<Vector4> Shields { get; } = new();

        public List<Vector3> Turrets { get; } = new();

        public List<Vector2> Checks { get; } = new();

        public List<Vector2> Spikes { get; } = new();

        public List<Vector3> Gears { get; } = new();

        public List<Roamer> Roamers { get; } = new();

        public List<Zone> Zones { get; } = new();

        public List<Slab> Slabs { get; } = new();

        public List<Slab> Doors { get; } = new();

        public List<Vector2> Keys { get; } = new();

        public bool Solid(int x, int y) =>
            x < 0 || y < 0 || x >= Width || y >= Height || _cells[y * Width + x] == '#';

        public bool Hazard(int x, int y) =>
            x >= 0 && y >= 0 && x < Width && y < Height && _cells[y * Width + x] == 'x';

        internal static float ParseFloat(string text)
        {
            float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float number);
            return number;
        }
    }
}
