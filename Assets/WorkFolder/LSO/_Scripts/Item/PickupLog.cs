using System.Collections.Generic;

namespace WorkFolder.LSO._Scripts.Item
{
    /// <summary>
    /// 영구 아이템을 위한 스태틱 클래스
    /// 여기에 기록해서 먹었는지 안 먹었는지 구분함
    /// </summary>
    public static class PickupLog
    {
        private static readonly HashSet<string> Collected = new();

        public static int HeartPieces { get; private set; }

        public static bool Has(string id) => Collected.Contains(id);

        public static void Add(string id) => Collected.Add(id);
        
        
        //갯수 기록용
        public static void AddHeartPiece(string id)
        {
            if (Collected.Add(id))
                HeartPieces++;
        }

        public static void Clear()
        {
            Collected.Clear();
            HeartPieces = 0;
        }
    }
}
