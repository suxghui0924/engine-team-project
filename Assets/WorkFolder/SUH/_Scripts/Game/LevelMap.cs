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
                string[] part = lines[2 + i].Split(' ');
                Vector2 point = new(ParseFloat(part[1]), ParseFloat(part[2]));

                if (part[0] == "R")
                {
                    Rails.Add(new ExitRail(point, new Vector2(ParseFloat(part[3]), ParseFloat(part[4])), new Vector2(ParseFloat(part[5]), ParseFloat(part[6]))));
                    continue;
                }

                switch (part[0])
                {
                    case "S": Start = point; break;
                    case "N": Entry = point; HasEntry = true; break;
                    case "E": Exits.Add(point); break;
                    case "X": Secrets.Add(point); break;
                    case "G": Gems.Add(point); break;
                    case "C": Checks.Add(point); break;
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

        public int Width { get; }

        public int Height { get; }

        public Vector2 Start { get; }

        public Vector2 Entry { get; }

        public bool HasEntry { get; }

        public List<ExitRail> Rails { get; } = new();

        public List<Vector2> Exits { get; } = new();

        public List<Vector2> Secrets { get; } = new();

        public List<Vector2> Gems { get; } = new();

        public List<Vector2> Checks { get; } = new();

        public List<Vector2> Spikes { get; } = new();

        public bool Solid(int x, int y) =>
            x < 0 || y < 0 || x >= Width || y >= Height || _cells[y * Width + x] == '#';

        public bool Hazard(int x, int y) =>
            x >= 0 && y >= 0 && x < Width && y < Height && _cells[y * Width + x] == 'x';

        private static float ParseFloat(string text)
        {
            float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float number);
            return number;
        }
    }
}
