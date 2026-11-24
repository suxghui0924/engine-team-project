using UnityEngine;

namespace WorkFolder.Chaehee._Scripts.RoomSystem
{
    public interface IRoomTransitionTarget
    {
        void MoveToRoomPosition(Vector3 position);
        
        void SetRoomTransitionLocked(bool locked);
        
    }
}