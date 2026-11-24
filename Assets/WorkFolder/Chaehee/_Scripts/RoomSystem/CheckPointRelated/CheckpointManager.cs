using Systems;
using System.Collections;
using CoreLib;
using UnityEngine;
using UnityEngine.Events;

public sealed class CheckpointManager : MonoBehaviour, ICheckpointRegistry
{
    [SerializeField] private RoomManager roomManager;
    [SerializeField] private UnityEvent onRespawned = new UnityEvent();
    private PoolItemSO savedRoom;
    private int savedRoomId;
    private Vector3 savedLocalPosition;
    private bool respawnRequested;
    public bool HasCheckpoint => savedRoom != null;
    public event System.Action Respawned;
    

    public void Register(RoomController room, Vector3 worldPosition)
    {
        if (room == null || room.RoomDataSo == null || room.Item == null) return;
        savedRoom = room.Item;
        savedRoomId = room.RoomDataSo.Id;
        //방 기준 좌표를 저장
        savedLocalPosition = room.transform.InverseTransformPoint(worldPosition);
    }

    
    public void Respawn()
    {
        
    }

    private void NotifyRespawned()
    {
        Respawned?.Invoke();
        onRespawned.Invoke();
    }
}
