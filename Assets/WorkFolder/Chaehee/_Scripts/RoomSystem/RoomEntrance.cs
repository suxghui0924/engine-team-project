using UnityEngine;

// 입구의 접근 감지 영역에 연결하는 스크립트

public class RoomEntrance : MonoBehaviour
{
  
    private IRoomNavigator roomManager;
    
   
    [Header("이 출구 또는 입구로 들어올 때 사용하는 식별자와 생성될 위치")]
    [SerializeField] private RoomArrivalKeySO ownKey; //나는 출구? 입구? 
    [SerializeField] private Transform arrivalPoint; //플레이어가 들어올때 어느 위치에 생성할까?
    
    [Header("이 출입구를 통과하면 갈 방과 그 방의 어느 위치에 생성될지 구분하는 키")] 
    [SerializeField] private RoomController destinationRoom; //이 출구 또는 입구로 나가면 어는 방으로 갈까?
    [SerializeField] private RoomArrivalKeySO destinationKey; //목적지 방의 입구 쪽으로, 출구 쪽으로?
    
    public RoomArrivalKeySO OwnKey => ownKey;
    public Transform ArrivalPoint => arrivalPoint;
    
   

    public void Initialize(IRoomNavigator manager)
    {
        roomManager = manager;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!collision.CompareTag("Player")) return;
        if (roomManager == null) return;
        
        if (destinationRoom == null)
        {
            Debug.LogWarning("Arrival Room을 연결하셈.", this);
            if (destinationKey == null)
            {
                Debug.LogWarning("destinationKey 비어있다");
            }
        }
        roomManager.MoveTo(destinationRoom, destinationKey);
    }
}
