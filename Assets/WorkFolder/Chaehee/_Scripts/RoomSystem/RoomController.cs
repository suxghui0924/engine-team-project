using System.Collections.Generic;
using System.Net;
using WorkFolder.LSO._Scripts.Enemy;
using Systems;
using UnityEngine;
using WorkFolder.Chaehee._Scripts.RoomSystem;

// 각 방의 부모 오브젝트에 연결ㅎ하도록
public class RoomController : MonoBehaviour, IPoolable
{
    [Header("Camera boundary")]
    [SerializeField] private PolygonCollider2D cameraBounds; 
    public PolygonCollider2D CameraBounds => cameraBounds;
    
    [SerializeField] private RoomDataSO roomDataSo;
    [SerializeField] private PoolItemSO poolItem;
    
    [SerializeField] private RoomEntrance[] entrances;
    [SerializeField] private RoomArrivalKeySO startingKey;
    [SerializeField] private RoomArrivalKeySO restartKey;
    
    public PoolItemSO Item => poolItem;
    public GameObject GameObject => gameObject;
    public RoomDataSO RoomDataSo => roomDataSo;
    
    public RoomArrivalKeySO StartingKey => startingKey;
    public RoomArrivalKeySO RestartKey => restartKey;
    
    public void Initialize(IRoomNavigator manager, ICheckpointRegistry checkpointRegistry)
    {
        foreach (Checkpoint checkpoint in GetComponentsInChildren<Checkpoint>(true))
        {
            if (checkpoint != null)
                checkpoint.Initialize(this, checkpointRegistry);
        }
        
        if (entrances == null) return;
        
        foreach (RoomEntrance entrance in entrances)
        {
            if (entrance == null) continue;
            entrance.Initialize(manager); //MoveTo로 호출하기 위해 manager넘겨준다
        }
    }
    public void ResetItem()
    {
        foreach (MonoBehaviour component in GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (component is IRoomResettable target)
            {
                target.ResetForRoom(); //ResetForRoom에 Respawn추가
            }
        }
    }

    public Transform GetArrivalPoint(RoomArrivalKeySO key)
    {
        if (key == null || entrances == null) return null;

        foreach (RoomEntrance entrance in entrances)
        {
            if (entrance != null && entrance.OwnKey == key)
                return entrance.ArrivalPoint;
        }

        return null;
    }
}
