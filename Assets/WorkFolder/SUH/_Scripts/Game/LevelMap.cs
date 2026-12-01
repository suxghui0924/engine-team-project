using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace WorkFolder.SUH._Scripts.Game
{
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

                switch (part[0])
                {
                    case "S": Start = point; break;
                    case "D": Entry = point; break;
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
                    _cells[y * width + x] = row[x];
            }
        }

        public int Width { get; }

        public int Height { get; }

        public Vector2 Start { get; }

        public Vector2 Entry { get; }

        public List<Vector2> Exits { get; } = new();

        public List<Vector2> Secrets { get; } = new();

        public List<Vector2> Gems { get; } = new();

        public List<Vector2> Checks { get; } = new();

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
