using UnityEngine;
using UnityEngine.InputSystem;

// 부모는 마우스 위치, 자식 Visual은 Animator만 담당합니다.
public sealed class CustomCrosshairUI : MonoBehaviour
{
    [SerializeField] private RectTransform canvasRect;
    [SerializeField] private RectTransform cursorRoot;
    [SerializeField] private Animator clickAnimator;
    private static readonly int ClickState = Animator.StringToHash("Base Layer.Click");
    private bool previousVisible;
    private CursorLockMode previousLock;

    private void OnEnable()
    {
        previousVisible = Cursor.visible; //처음 시작할때 커서의 visibility 저장
        previousLock = Cursor.lockState; //처음 시작할때 커서의 잠금 상태 저장
        Cursor.lockState = CursorLockMode.None; //자유롭게 움직이게하고
        Cursor.visible = false; //기본 커서를 숨긴다
    }

    private void Update()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null) return;
        
        Vector2 mousePosition = mouse.position.ReadValue();
        cursorRoot.position = new Vector3(mousePosition.x, mousePosition.y, cursorRoot.position.z);
        
        if (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame ||
            mouse.middleButton.wasPressedThisFrame || mouse.forwardButton.wasPressedThisFrame ||
            mouse.backButton.wasPressedThisFrame)
            ReplayClick();
    }

    public void ReplayClick()
    {
        if (clickAnimator == null) return;
        clickAnimator.Play(ClickState, 0, 0f);
        clickAnimator.Update(0f); //애니메이션 즉시 적용
    }

    private void OnApplicationFocus(bool focused)
    {
        if (focused && isActiveAndEnabled) Cursor.visible = false;
    }

    private void OnDisable()
    {
        Cursor.visible = previousVisible; //다시 원래로 돌아가게 하기
        Cursor.lockState = previousLock;
    }
}
