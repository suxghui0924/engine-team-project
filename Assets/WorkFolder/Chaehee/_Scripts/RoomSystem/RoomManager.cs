using System;
using System.Collections;
using System.Collections.Generic;
using Systems;
using UnityEngine;
using UnityEngine.Serialization;
using WorkFolder.Chaehee._Scripts.RoomSystem;
using WorkFolder.SUH._Scripts.Possession;


public class RoomManager : MonoBehaviour, IRoomNavigator
{
    [SerializeField] private MonoBehaviour roomPlayerComponent;
    [SerializeField] private RoomController startingRoom;
    [SerializeField] private RoomFadeController fadeController;
    [SerializeField] private PoolManager poolManager;
    [SerializeField] private PossessionController possession;
    [SerializeField] CheckpointManager checkpointManager;
    
    private IRoomTransitionTarget roomPlayer;

    public event Action<RoomController> OnRoomActivated;

    private Transform _spawnPoint;
    private bool _restartPending;
    
    private bool IsTransitioning { get; set; }

    private RoomController _currentRoom;

    private void Awake()
    {
        roomPlayer = roomPlayerComponent as IRoomTransitionTarget;
    }

    private void OnEnable() => possession.PlayerDied += HandleDeath;

    private void OnDisable() => possession.PlayerDied -= HandleDeath;

    private void HandleDeath()
    {
        if (IsTransitioning)
        {
            _restartPending = true;
            return;
        }

        RestartCurrentRoom();
    }

    private void Start()
    {
        if (roomPlayer == null || startingRoom == null)
        {
            Debug.LogError("Player와 Starting Room을 연결.", this);
            return;
        }
        
        if (startingRoom.RoomDataSo == null || startingRoom.StartingKey == null)
        {
            Debug.LogError("시작 방의 Room Data와 starting Key를 연결.", this);
            return;
        }
        
        if (poolManager == null || startingRoom.Item == null) return;
        
        var item= poolManager.Pop(startingRoom.Item.ItemName);
        
        if (item is RoomController room)
        {
            if (room == null) return;
            
            room.transform.position = room.RoomDataSo.RoomSpawnPos;
            
            //꺼낸 방의 Entrance들에 Manager 전달
            InitializeRoom(room);

            //꺼낸 실제 방을 현재 방으로 기록
            _currentRoom = room;

            if (_currentRoom == null || roomPlayer == null)
                return;
            
            _spawnPoint = _currentRoom.GetArrivalPoint(startingRoom.StartingKey);

            if (_spawnPoint == null) return;
            
            roomPlayer.MoveToRoomPosition(_spawnPoint.position);
            
            OnRoomActivated?.Invoke(_currentRoom);
        }
        else
        {
            Debug.LogError("시작 방을 꺼내지 못했거나 방이 아닌 객체", this);

            if (item != null)
                poolManager.Push(item);
        }
    }

    public void MoveTo(RoomController destinationRoom, RoomArrivalKeySO destinationKey)
    {
        if (roomPlayer == null || _currentRoom == null)
        {
            Debug.LogWarning("roomPlayer, currentRoom 확인 부탁", this);
            return;
        }
        if (destinationRoom == null)
        {
            Debug.LogWarning("목적지 방 확인", this);
        }
        else
        {
            if (destinationRoom.RoomDataSo == null)
            {
                Debug.LogWarning("destinationRoom의 RoomData 비어있음", this);
                return;
            }
        
            if (destinationRoom.RoomDataSo.Id == _currentRoom.RoomDataSo.Id) return;
        }

        if (IsTransitioning) return;

        if (fadeController == null)
        {
            Debug.LogWarning("Fade Controller를 연결.", this);
            return;
        }
        
        IsTransitioning = true;
        
        StartCoroutine(TransitionRoom(destinationRoom, destinationKey));
        
    }

    private IEnumerator TransitionRoom(RoomController destinationRoom, RoomArrivalKeySO destinationKey)
    {
        roomPlayer.SetRoomTransitionLocked(true);
        yield return fadeController.FadeToBlack();

        if (destinationRoom == null)
        {
            Transform point = _currentRoom.GetArrivalPoint(_currentRoom.RestartKey);
            
            if (point != null)
            {
                roomPlayer.MoveToRoomPosition(point.position);
            }
        }
        else
        {
            var room = poolManager.Pop(destinationRoom.Item.ItemName);

            if (room is RoomController nextRoom)
            {
                if (nextRoom != null)
                {
                    _spawnPoint = nextRoom.GetArrivalPoint(destinationKey);
                    if (nextRoom.RoomDataSo != null && _spawnPoint != null)
                    {
                        RoomController previousRoom = _currentRoom;

                        nextRoom.GameObject.transform.position = nextRoom.RoomDataSo.RoomSpawnPos;
                        InitializeRoom(nextRoom);

                        roomPlayer.MoveToRoomPosition(_spawnPoint.position);

                        _currentRoom = nextRoom;
                        poolManager.Push(previousRoom);
                        
                        OnRoomActivated?.Invoke(_currentRoom);
                    }
                    else
                    {
                        Debug.LogError("다음 방의 정보 또는 다음 방에 플레이어가 생성될 위치가 없음");
                        poolManager.Push(nextRoom);
                    }
                }
            }
        }
        
        yield return fadeController.FadeFromBlack();
        
        roomPlayer.SetRoomTransitionLocked(false);
        IsTransitioning = false;

        if (_restartPending)
        {
            _restartPending = false;
            RestartCurrentRoom();
        }
    }
    
    public void InitializeRoom(RoomController room)
    {
        if (room == null)
        {
            Debug.LogWarning("초기화할 방이 없음.", this);
            return;
        }

        room.Initialize(this, checkpointManager);
    }
    
    public void RestartCurrentRoom()
    {
        if (IsTransitioning) return;
        
        if (_currentRoom == null || roomPlayer == null)
        {
            Debug.LogWarning("currentRoom, roomPlayer, 현재방에서 플레이어 시작위치 비어있음", this);
            return;
        }
        
        if (_currentRoom.RestartKey == null) return;
        _spawnPoint = _currentRoom.GetArrivalPoint(_currentRoom.RestartKey);
        if (_spawnPoint == null) return;
        
        _currentRoom.ResetItem();
        possession.Revive();
        roomPlayer.MoveToRoomPosition(_spawnPoint.position);
    }

}
