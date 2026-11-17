using UnityEngine;


[RequireComponent(typeof(Collider2D))]
public sealed class Checkpoint : MonoBehaviour
{
    [SerializeField] private Transform respawnPoint; //플레이어가 다시 나타날 정확한 위치정장 변수
    [Tooltip("Regular check, save on touch")]
    [SerializeField] private bool saveOnTouch = true;
    private RoomController room; //이 체크포인트가 속한 실제 방 저장
    private CheckpointManager manager; //체크포인트 기록을 보관한다 CheckPoint 메니저가

    public void Initialize(RoomController owner, CheckpointManager checkpointManager)
    {
        room = owner;
        manager = checkpointManager;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!saveOnTouch) return;
        if (!IsPlayer(other)) return;
        SaveCheckpoint();
    }

    private bool IsPlayer(Collider2D collider)
    {
        Transform player = collider.transform;

        while (player != null)
        {
            if (player.CompareTag("Player")) return true;
            player = player.parent;
        }
        return false;
    }

    // 인터랙터가 상호작용 입력을 확인한 뒤 아래 Interact 함수 호출
    public void Interact()
    {
        SaveCheckpoint();
    }

    private void SaveCheckpoint()
    {
        if (room == null || manager == null) return;
        manager.Register(room, respawnPoint != null ? respawnPoint.position : transform.position);
    }

    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }
}
