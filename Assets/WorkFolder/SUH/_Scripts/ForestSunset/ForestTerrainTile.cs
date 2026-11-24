using System;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace WorkFolder.SUH._Scripts.ForestSunset
{
    [CreateAssetMenu(menuName = "SUH/ForestTerrainTile", fileName = "ForestTerrainTile")]
    public sealed class ForestTerrainTile : TileBase
    {
        private const int Period = 4;

        private static readonly Vector3Int[] Offsets =
        {
            new(-1, 1, 0), new(0, 1, 0), new(1, 1, 0),
            new(-1, 0, 0), new(1, 0, 0),
            new(-1, -1, 0), new(0, -1, 0), new(1, -1, 0)
        };

        // 모양 번호 * 16 + (y mod 4) * 4 + (x mod 4) 순서. 4x4칸마다 흙 무늬가 이어진다
        [SerializeField] private Sprite[] _sprites;
        // 이웃 마스크(NW, N, NE, W, E, SW, S, SE 비트) -> 모양 번호
        [SerializeField] private int[] _maskToShape = new int[256];
        // 흙과 돌처럼 같은 땅으로 이어 붙일 타일
        [SerializeField] private TileBase[] _connectsTo;
        [SerializeField] private Tile.ColliderType _colliderType = Tile.ColliderType.Grid;

        public override void RefreshTile(Vector3Int position, ITilemap tilemap)
        {
            for (int y = -1; y <= 1; y++)
                for (int x = -1; x <= 1; x++)
                    tilemap.RefreshTile(position + new Vector3Int(x, y, 0));
        }

        public override void GetTileData(Vector3Int position, ITilemap tilemap, ref TileData tileData)
        {
            int shape = _maskToShape[GetMask(position, tilemap)];
            tileData.sprite = _sprites[shape * Period * Period + Wrap(position.y) * Period + Wrap(position.x)];
            tileData.color = Color.white;
            tileData.transform = Matrix4x4.identity;
            tileData.flags = TileFlags.LockTransform | TileFlags.LockColor;
            tileData.colliderType = _colliderType;
        }

        private int GetMask(Vector3Int position, ITilemap tilemap)
        {
            int mask = 0;
            for (int i = 0; i < Offsets.Length; i++)
            {
                if (IsGround(tilemap.GetTile(position + Offsets[i])))
                    mask |= 1 << i;
            }
            return ClearLooseCorners(mask);
        }

        private bool IsGround(TileBase tile) => tile == this || Array.IndexOf(_connectsTo, tile) >= 0;

        // 대각선 칸은 양옆 두 칸이 모두 땅일 때만 센다
        private static int ClearLooseCorners(int mask)
        {
            bool north = (mask & 2) != 0;
            bool west = (mask & 8) != 0;
            bool east = (mask & 16) != 0;
            bool south = (mask & 64) != 0;
            if (!(north && west))
                mask &= ~1;
            if (!(north && east))
                mask &= ~4;
            if (!(south && west))
                mask &= ~32;
            if (!(south && east))
                mask &= ~128;
            return mask;
        }

        private static int Wrap(int coordinate) => (coordinate % Period + Period) % Period;
    }
}
