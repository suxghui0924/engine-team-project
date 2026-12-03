using UnityEngine;

namespace WorkFolder.SUH._Scripts.Game
{
    internal sealed class LevelSpawn
    {
        private readonly string[] _part;

        public string Token => _part[0];
        public string Id => _part[^1];
        public Vector2 Pos { get; }

        public LevelSpawn(string[] part, Vector2 pos)
        {
            _part = part;
            Pos = pos;
        }

        public float Number(int index) => LevelMap.ParseFloat(_part[index]);

        public Vector2 Pair(int index) => new(Number(index), Number(index + 1));
    }
}
