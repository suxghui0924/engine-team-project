using Systems;
using UnityEngine;


[CreateAssetMenu(fileName = "Room Data", menuName = "SO/Room Data")]
public class RoomDataSO : ScriptableObject
{
    [SerializeField] private int id;
    [SerializeField] private string desc;
    [SerializeField] private string roomName;
    [SerializeField] private PoolItemSO poolItem;
    // 방 루트의 월드 좌표. 방 내부의 플레이어 Spawn 위치와는 다르다
    [SerializeField] private Vector2 roomSpawnPos;

    public int Id => id;
    public string Description => desc;
    public string RoomName => roomName;
    public PoolItemSO PoolItem => poolItem;
    public Vector2 RoomSpawnPos => roomSpawnPos;
    
}

