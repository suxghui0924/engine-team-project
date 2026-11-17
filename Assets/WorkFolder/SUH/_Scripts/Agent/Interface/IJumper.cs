using UnityEngine;

namespace WorkFolder.SUH._Scripts.Agent.Interface
{
    public interface IJumper
    {
        bool IsGrounded { get; }
        bool CanDoubleJump { get; }

        void SetJump(Vector2 direction);
        void ReleaseJump();
        void Tick(bool isGrounded, bool isDashing);
        void RestoreJump();
        void CancelJump();
    }
}
