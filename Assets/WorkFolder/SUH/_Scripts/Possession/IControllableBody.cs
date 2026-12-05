using UnityEngine;

namespace WorkFolder.SUH._Scripts.Possession
{
    // 입력을 받아 움직일 수 있는 몸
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
