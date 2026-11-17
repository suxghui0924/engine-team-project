using Unity.Cinemachine;
using UnityEngine;

namespace WorkFolder.LSO._Scripts.CameraSystem
{
    public sealed class RoomConfinerBinder : MonoBehaviour
    {
        [SerializeField] private RoomManager roomManager;
        [SerializeField] private CinemachineConfiner2D confiner;

        private void OnEnable() => roomManager.OnRoomActivated += Bind;

        private void OnDisable() => roomManager.OnRoomActivated -= Bind;

        private void Bind(RoomController room)
        {
            confiner.BoundingShape2D = room.CameraBounds;
            confiner.InvalidateBoundingShapeCache();
        }
    }
}
