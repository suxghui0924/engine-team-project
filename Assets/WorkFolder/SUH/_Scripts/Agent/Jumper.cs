using System;
using DevLib.ModuleSystem;
using UnityEngine;
using WorkFolder.SUH._Scripts.Agent.Interface;

namespace WorkFolder.SUH._Scripts.Agent
{
    public sealed class Jumper : MonoModule, IJumper, IAfterInitModule
    {
        [Header("Jump")]
        [SerializeField] private float _jumpSpeed = 10.5f;
        [SerializeField] private float _doubleJumpSpeed = 9f;
        [SerializeField] private float _jumpBufferTime = .12f;
        [SerializeField] private float _coyoteTime = .1f;
        [SerializeField] private float _jumpCutRate = .5f;
        [SerializeField] private float _maxFallSpeed = 20f;
        // 점프 시작 후 이 시간 동안은 키를 떼도 잘리지 않는다 (짧게 탭해도 최소 높이 보장)
        [SerializeField] private float _minJumpTime = .08f;

        private Rigidbody2D _rigidbody;
        private float _lastGroundTime = float.NegativeInfinity;
        private float _lastJumpTime = float.NegativeInfinity;
        private float _jumpStartTime = float.NegativeInfinity;
        private bool _jumpHeld;
        private bool _jumpActive;
        private bool _jumpCut;
        private Func<bool> _groundCheck;

        public bool CanDoubleJump { get; private set; } = true;
        public int JumpSequence { get; private set; }
        public bool CanHangAtApex => _jumpActive && _jumpHeld && !_jumpCut;
        public bool IsGrounded => _groundCheck();

        private void OnDisable()
        {
            CancelJump();
        }

        public void Configure(float jumpSpeed, float bufferTime, float coyoteTime,
            float cutRate, Func<bool> groundCheck, float maxFallSpeed = 20f, float doubleJumpSpeed = 0f)
        {
            _jumpSpeed = Mathf.Max(0f, jumpSpeed);
            _doubleJumpSpeed = doubleJumpSpeed > 0f ? doubleJumpSpeed : _jumpSpeed * 0.85f;
            _jumpBufferTime = Mathf.Max(0f, bufferTime);
            _coyoteTime = Mathf.Max(0f, coyoteTime);
            _jumpCutRate = Mathf.Clamp01(cutRate);
            _groundCheck = groundCheck;
            _maxFallSpeed = Mathf.Max(1f, maxFallSpeed);
        }

        public void AfterInit()
        {
            _rigidbody = Owner.GetComponent<Rigidbody2D>();
        }

        public void SetJump(Vector2 direction)
        {
            _lastJumpTime = Time.time;
            _jumpHeld = true;
        }

        public void ReleaseJump()
        {
            _jumpHeld = false;
            TryCutJump();
        }

        public void Tick(bool isGrounded, bool isDashing)
        {
            if (isGrounded)
            {
                _lastGroundTime = Time.time;
                _jumpActive = false;
            }

            if (isDashing)
            {
                _jumpActive = false;
                return;
            }

            bool canGroundJump = Time.time - _lastGroundTime <= _coyoteTime;
            bool hasBufferedJump = Time.time - _lastJumpTime <= _jumpBufferTime;

            if (hasBufferedJump)
            {
                if (canGroundJump)
                    StartJump();
                else if (CanDoubleJump)
                    StartDoubleJump();
            }

            TryCutJump();

            if (_rigidbody.linearVelocity.y < -_maxFallSpeed)
            {
                Vector2 velocity = _rigidbody.linearVelocity;
                velocity.y = -_maxFallSpeed;
                _rigidbody.linearVelocity = velocity;
            }
        }

        public void RestoreJump()
        {
            CanDoubleJump = true;
        }

        public void CancelJump()
        {
            _lastGroundTime = float.NegativeInfinity;
            _lastJumpTime = float.NegativeInfinity;
            _jumpHeld = false;
            _jumpActive = false;
            _jumpCut = false;
        }

        // 최소 점프 시간이 지나기 전에는 자르지 않는다.
        // (탭 입력이 FixedUpdate 사이에 눌렸다 떼지면 점프 시작과 동시에 잘려 1/4 높이밖에 안 나오던 문제)
        private void TryCutJump()
        {
            if (!_jumpActive || _jumpHeld || _jumpCut || _rigidbody.linearVelocity.y <= 0f)
                return;
            if (Time.time - _jumpStartTime < _minJumpTime)
                return;

            Vector2 velocity = _rigidbody.linearVelocity;
            velocity.y *= _jumpCutRate;
            _rigidbody.linearVelocity = velocity;
            _jumpCut = true;
        }

        private void StartJump()
        {
            JumpSequence++;
            _lastJumpTime = float.NegativeInfinity;
            _lastGroundTime = float.NegativeInfinity;
            _jumpStartTime = Time.time;
            _jumpActive = true;
            _jumpCut = false;

            Vector2 velocity = _rigidbody.linearVelocity;
            velocity.y = _jumpSpeed;
            _rigidbody.linearVelocity = velocity;
        }

        private void StartDoubleJump()
        {
            CanDoubleJump = false;
            JumpSequence++;
            _lastJumpTime = float.NegativeInfinity;
            _jumpStartTime = Time.time;
            _jumpActive = true;
            _jumpCut = false;

            Vector2 velocity = _rigidbody.linearVelocity;
            // 이전 상승 속도를 덮어써서 2단 점프가 겹쳐 두 배로 솟지 않게 한다
            velocity.y = _doubleJumpSpeed;
            _rigidbody.linearVelocity = velocity;
        }
    }
}
