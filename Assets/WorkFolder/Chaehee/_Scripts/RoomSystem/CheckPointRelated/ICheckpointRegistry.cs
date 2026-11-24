using UnityEngine;

public interface ICheckpointRegistry
{
   void Register(RoomController room, Vector3 worldPosition);
}
