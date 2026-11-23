using UnityEngine;

using DevLib.ModuleSystem;
using WorkFolder.SUH._Scripts.Agent.Interface;

namespace WorkFolder.SUH._Scripts.Agent
{
    public sealed class AgentRenderer : MonoModule, IAgentRenderer, IAfterInitModule
    {
        [SerializeField] private bool _faceRight = true;

        private SpriteRenderer _spriteRenderer;

        public bool IsFacingRight { get; private set; } = true;

        public void AfterInit()
        {
            _spriteRenderer = Owner.GetComponentInChildren<SpriteRenderer>();
            IsFacingRight = _faceRight != _spriteRenderer.flipX;
        }

        public void Flip(float direction)
        {
            if (Mathf.Abs(direction) < 0.01f)
                return;

            IsFacingRight = direction > 0f;

            _spriteRenderer.flipX = IsFacingRight != _faceRight;
        }
    }
}
