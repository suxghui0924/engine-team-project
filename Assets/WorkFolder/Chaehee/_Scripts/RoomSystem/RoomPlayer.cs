using UnityEngine;
using UnityEngine.InputSystem;
using WorkFolder.Chaehee._Scripts.RoomSystem;

// 테스트용 Player에 연결합니다. 실제 플레이어 코드와 동시에 사용하지 마세요.
// Rigidbody2D: Dynamic, Gravity Scale 0, Freeze Rotation Z 체크.
// BoxCollider2D: Is Trigger 끄기. Player 태그 지정.
[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public sealed class RoomPlayer : MonoBehaviour, IRoomTransitionTarget
{
    // [후속 과제: 페이드 중 입력 차단]
    // 현재 Manager의 isTransitioning은 방 이동 요청만 막고 이 이동 코드는 막지 않습니다.
    // 테스트 플레이어이므로 사용자 과제 대신 필요할 때 요청하면 별도로 구현할 수 있습니다.
    // 연결 방향: 입력 허용 상태 필드 + Manager가 호출할 잠금/해제 함수.
    // 잠글 때 movement와 Rigidbody2D 속도를 0으로 만들고 Update/FixedUpdate도 잠금을 확인합니다.
    // 단순 movement=0만으로는 다음 Update에서 입력이 다시 채워지므로 충분하지 않습니다.
    // Manager는 암전 전 잠그고 밝아짐 후 해제하며 실패 경로에서도 복구해야 합니다.
    // 실제 플레이어 통합 시 이동 외에 공격/스킬/빙의도 공통 잠금을 적용해야 합니다.
    [SerializeField, Min(0f)] private float speed = 5f;
    private Rigidbody2D body;
    private Vector2 movement;

    private bool roomTransitionLocked;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
    }

    private void Update()
    {
        movement = Vector2.zero;

        if (roomTransitionLocked) return; 
        
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        float horizontal = 0f;
        float vertical = 0f;
        if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) horizontal -= 1f;
        if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) horizontal += 1f;
        if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) vertical -= 1f;
        if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) vertical += 1f;
        movement = new Vector2(horizontal, vertical).normalized;
    }

    private void FixedUpdate()
    {
        if (roomTransitionLocked) return;
        
        body.linearVelocity = movement * speed;
    }
    

    private void OnDisable()
    {
        movement = Vector2.zero;
        if (body != null) body.linearVelocity = Vector2.zero;
    }

    public void MoveToRoomPosition(Vector3 position)
    {
        if (body == null) body = GetComponent<Rigidbody2D>();
        movement = Vector2.zero;
        body.linearVelocity = Vector2.zero;
        body.angularVelocity = 0f;
        transform.position = position;
        body.position = new Vector2(position.x, position.y);
        Physics2D.SyncTransforms();
    }

    public void SetRoomTransitionLocked(bool locked)
    {
        roomTransitionLocked = locked;

        if (locked)
        {
            movement = Vector2.zero;
            body.linearVelocity = Vector2.zero;
        }
    }
}
