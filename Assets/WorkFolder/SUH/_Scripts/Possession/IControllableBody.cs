using UnityEngine;

namespace WorkFolder.SUH._Scripts.Possession
{
    /// <summary>
    /// 입력을 받아줄 수 있는 애가 상속하는 클래스
    /// </summary>
    public interface IControllableBody
    {
        Transform CameraTarget { get; }

        void SetMove(Vector2 direction);
        void PressJump();
        void ReleaseJump();
        void PressDash();
        void PressAttack();
        
        void OnControlGained();
        void OnControlLost();
    }
}
