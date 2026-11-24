using UnityEngine;

using DevLib.ModuleSystem;
using WorkFolder.SUH._Scripts.Agent.Interface;

namespace WorkFolder.SUH._Scripts.Agent
{
    public class Agent : ModuleOwner
    {
        
        private float _moveInput;
        private float _stunTimer;
        private bool _wasGrounded;

        public IMover Movement { get; private set; }
        public IJumper Jumper { get; private set; }
        public IDash Dash { get; private set; }
        public IAgentRenderer Renderer { get; private set; }
        public AgentAnimator Animator { get; private set; }

        protected virtual void FixedUpdate()
        {
            bool isGrounded = Jumper.IsGrounded && Movement.Velocity.y <= 0f;
            bool canLand = isGrounded && !Dash.IsDashing;
            if (canLand && !_wasGrounded)
                RestoreAirActions();

            _wasGrounded = canLand;
            Dash.Tick(isGrounded);
            Jumper.Tick(isGrounded && !Dash.IsDashing, Dash.IsDashing);

            if (_stunTimer > 0f)
            {
                _stunTimer -= Time.fixedDeltaTime;
                return;
            }

            if (!Dash.IsDashing)
                Movement.MoveRigidbody(_moveInput);
        }

        protected virtual void LateUpdate()
        {
            if (!Dash.IsDashing)
                Renderer.Flip(_moveInput);
            Animator.SetSpeed(Movement.Velocity.x);
        }

        protected virtual void OnDisable()
        {
            _moveInput = 0f;
            _stunTimer = 0f;
            _wasGrounded = false;
            Dash.CancelDash();
            Jumper.CancelJump();
            Movement.StopImplement();
            Animator.SetSpeed(0f);
        }

        public void SetMove(float direction)
        {
            _moveInput = Mathf.Clamp(direction, -1f, 1f);
        }

        public void SetJump()
        {
            Jumper.SetJump(Vector2.up);
        }

        public void ReleaseJump()
        {
            Jumper.ReleaseJump();
        }

        public void SetDash()
        {
            if (Dash.IsDashing)
                return;

            float direction = Mathf.Abs(_moveInput) >= .01f ? _moveInput : (Renderer.IsFacingRight ? 1f : -1f);
            Renderer.Flip(direction);
            Dash.SetDash(direction);
        }

        public void ApplyHitStun(float duration)
        {
            _stunTimer = Mathf.Max(_stunTimer, duration);
        }

        public void OnPossessionSucceeded()
        {
            Dash.CancelDash();
            Jumper.CancelJump();
            RestoreAirActions();
        }
        
        protected override void InitializeModules()
        {
            Movement = GetModule<IMover>();
            Jumper = GetModule<IJumper>();
            Dash = GetModule<IDash>();
            Renderer = GetModule<IAgentRenderer>();
            Animator = GetModule<AgentAnimator>();

            base.InitializeModules();
        }

        private void RestoreAirActions()
        {
            Jumper.RestoreJump();
            Dash.RestoreDash();
        }
    }
}
