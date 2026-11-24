using DevLib.ModuleSystem;
using UnityEngine;
using WorkFolder.SUH._Scripts.Agent.Interface;

namespace WorkFolder.SUH._Scripts.Agent
{
    public sealed class Dash : MonoModule, IDash, IAfterInitModule
    {
        [SerializeField] private float _dashSpeed = 12f;
        [SerializeField] private float _dashTime = .15f;
        [SerializeField] private float _dashCoolTime = .4f;

        private Rigidbody2D _rigidbody;
        private float _dashDirection;
        private float _dashEnd;
        private float _nextDashTime;
        private float _gravityScale;
        private bool _dashPending;

        public bool IsDashing { get; private set; }
        public bool CanAirDash { get; private set; } = true;

        public void Configure(float speed, float duration, float cooldown)
        {
            _dashSpeed = Mathf.Max(0f, speed);
            _dashTime = Mathf.Max(.01f, duration);
            _dashCoolTime = Mathf.Max(_dashTime, cooldown);
        }

        private void OnDisable()
        {
            CancelDash();
        }

        public void AfterInit()
        {
            _rigidbody = Owner.GetComponent<Rigidbody2D>();
        }

        public void SetDash(float direction)
        {
            if (IsDashing || Mathf.Abs(direction) < .01f)
                return;

            _dashDirection = Mathf.Sign(direction);
            _dashPending = true;
        }

        public void Tick(bool isGrounded)
        {
            if (IsDashing && Time.time >= _dashEnd)
                StopDash();

            if (_dashPending)
                StartDash(isGrounded);

            if (!IsDashing)
                return;

            if (!isGrounded)
                CanAirDash = false;

            _rigidbody.linearVelocity = new Vector2(_dashDirection * _dashSpeed, 0f);
        }

        public void RestoreDash()
        {
            CanAirDash = true;
        }

        public void CancelDash()
        {
            _dashPending = false;
            StopDash();
        }

        private void StartDash(bool isGrounded)
        {
            _dashPending = false;
            if (Time.time < _nextDashTime || (!isGrounded && !CanAirDash))
                return;

            _gravityScale = _rigidbody.gravityScale;
            _rigidbody.gravityScale = 0f;
            _dashEnd = Time.time + _dashTime;
            _nextDashTime = Time.time + _dashCoolTime;
            IsDashing = true;
        }

        private void StopDash()
        {
            if (!IsDashing)
                return;

            _rigidbody.gravityScale = _gravityScale;
            Vector2 velocity = _rigidbody.linearVelocity;
            velocity.x = 0f;
            _rigidbody.linearVelocity = velocity;
            IsDashing = false;
        }
    }
}
