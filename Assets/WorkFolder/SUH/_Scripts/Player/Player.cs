using System.Threading;
using CombatSystem;
using Cysharp.Threading.Tasks;
using DevLib.InputSO;
using UnityEngine;
using WorkFolder.LSO._Scripts.CameraSystem;
using WorkFolder.SUH._Scripts.Agent;
using WorkFolder.SUH._Scripts.Possession;

namespace WorkFolder.SUH._Scripts.Player
{
    public enum CurrentState
    {
        IdleState,
        MoveState,
        DashState,
        JumpState,
        SoulState,
        DeadState
    }

    public sealed class Player : Agent.Agent, ICameraState, IControllableBody, IDamageable
    {
        [SerializeField] private InputSO _playerInput;

        [Header("Move")]
        [SerializeField] private float _moveSpeed = 8.3f;
        [SerializeField] private float _inputDeadZone = .2f;

        [Header("Jump")]
        [SerializeField] private float _jumpSpeed = 10.5f;
        [SerializeField] private float _doubleJumpSpeed = 9f;
        [SerializeField] private float _jumpCutRate = .5f;
        [SerializeField] private float _jumpBufferTime = .12f;
        [SerializeField] private float _coyoteTime = .1f;
        [SerializeField] private float _fallGravityMultiplier = 1.35f;
        [SerializeField] private float _maxFallSpeed = 20f;
        [SerializeField] private float _baseGravityScale = 3.5f;
        // 점프 높이 배율. 2면 두 배 높이 (속도는 √배율 만큼 곱해진다)
        [SerializeField] private float _jumpHeightMultiplier = 2f;

        [Header("Dash")]
        [SerializeField] private float _dashSpeed = 20f;
        [SerializeField] private float _dashDuration = .16f;
        [SerializeField] private float _dashCooldown = .4f;

        [Header("Ground")]
        [SerializeField] private LayerMask _groundLayers = 1 << 6;
        [SerializeField] private float _groundCheckDistance = .04f;

        // 정점 체공 시간이 0 이면 끈다
        [Header("Apex")]
        [SerializeField] private float _apexHangTime = 0f;
        [SerializeField] private float _apexGravityMultiplier = 1f;

        [Header("Hit")]
        [SerializeField] private float _hitStunTime = .18f;
        [SerializeField] private float _invincibleTime = .6f;

        private CancellationToken _destroyToken;
        private Rigidbody2D _body;
        private Collider2D[] _bodyColliders;
        private readonly RaycastHit2D[] _groundHits = new RaycastHit2D[16];
        private ContactFilter2D _groundFilter;
        private Jumper _playerJumper;
        private int _lastJumpSequence;
        private float _apexHangRemaining;
        private bool _apexHangUsed;

        [field: SerializeField] public CurrentState CurrentState { get; private set; }
        public IHealth Health { get; private set; }
        public float VerticalVelocity => Movement.Velocity.y;
        public bool IsStable => CheckGrounded();
        public bool IsFacingRight => Renderer.IsFacingRight;
        public InputSO Input => _playerInput;
        public bool HasExternalController { get; set; }
        public Transform CameraTarget { get; private set; }

        private float MoveDirection => Mathf.Abs(_playerInput.MovementInput.x) > _inputDeadZone
            ? Mathf.Sign(_playerInput.MovementInput.x) : 0f;

        protected override void Awake()
        {
            base.Awake();
            CurrentState = CurrentState.IdleState;
            _destroyToken = this.GetCancellationTokenOnDestroy();
            _body = GetComponent<Rigidbody2D>();
            _bodyColliders = GetComponentsInChildren<Collider2D>();
            _groundFilter = new ContactFilter2D { useTriggers = false };
            _groundFilter.SetLayerMask(_groundLayers);

            _body.gravityScale = _baseGravityScale;
            _body.interpolation = RigidbodyInterpolation2D.Interpolate;
            _body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            _playerJumper = GetModule<Jumper>();
            ApplyWaterScale(1f, 1f, 1f);
        }

        private void OnEnable()
        {
            _playerInput.OnKeyPressJump += HandleJump;
            _playerInput.OnKeyReleaseJump += HandleJumpRelease;
            _playerInput.OnKeyPressDash += HandleDash;
        }

        protected override void OnDisable()
        {
            _playerInput.OnKeyPressJump -= HandleJump;
            _playerInput.OnKeyReleaseJump -= HandleJumpRelease;
            _playerInput.OnKeyPressDash -= HandleDash;
            base.OnDisable();
            _apexHangRemaining = 0f;
            _apexHangUsed = false;
            _body.gravityScale = _baseGravityScale;
        }

        protected override void FixedUpdate()
        {
            if (!HasExternalController)
                SetMove(MoveDirection);
            base.FixedUpdate();

            if (Dash.IsDashing)
            {
                _apexHangRemaining = 0f;
                return;
            }

            Vector2 velocity = _body.linearVelocity;
            if (_lastJumpSequence != _playerJumper.JumpSequence)
            {
                _lastJumpSequence = _playerJumper.JumpSequence;
                _apexHangUsed = false;
                _apexHangRemaining = 0f;
            }

            if (_apexHangTime > 0f)
            {
                if (!_playerJumper.CanHangAtApex)
                    _apexHangRemaining = 0f;
                else if (!_apexHangUsed && velocity.y > 0f &&
                         velocity.y <= Mathf.Abs(Physics2D.gravity.y) * _baseGravityScale * Time.fixedDeltaTime)
                {
                    _apexHangUsed = true;
                    _apexHangRemaining = _apexHangTime;
                }
            }

            float targetGravity = _baseGravityScale * (velocity.y < 0f ? _fallGravityMultiplier : 1f);
            if (_apexHangRemaining > 0f)
            {
                float hangFraction = Mathf.Clamp01(_apexHangRemaining / Time.fixedDeltaTime);
                targetGravity = Mathf.Lerp(targetGravity, _baseGravityScale * _apexGravityMultiplier, hangFraction);
                _apexHangRemaining = Mathf.Max(0f, _apexHangRemaining - Time.fixedDeltaTime);
            }
            _body.gravityScale = targetGravity;

            if (velocity.y < -_maxFallSpeed)
                velocity.y = -_maxFallSpeed;

            _body.linearVelocity = velocity;
        }

        void IControllableBody.SetMove(Vector2 direction) => SetMove(
            Mathf.Abs(direction.x) > _inputDeadZone ? Mathf.Sign(direction.x) : 0f);
        public void PressJump() => SetJump();
        public void PressDash() => SetDash();
        // 플레이어 공격 모듈은 아직 연결 전이다
        public void PressAttack() { }
        public void OnControlGained() => OnPossessionSucceeded();

        public void OnControlLost()
        {
            SetMove(0f);
            Dash.CancelDash();
            Jumper.CancelJump();
            Movement.StopImplement();
            _apexHangRemaining = 0f;
        }

        public void ApplyWaterScale(float speed, float jump, float dash)
        {
            GetModule<Mover>().ConfigureSpeed(_moveSpeed * speed);
            // 높이 ∝ 속도² 이므로 높이 N배 = 속도 √N배
            float heightScale = Mathf.Sqrt(_jumpHeightMultiplier);
            _playerJumper.Configure(_jumpSpeed * jump * heightScale, _jumpBufferTime, _coyoteTime,
                _jumpCutRate, CheckGrounded, _maxFallSpeed, _doubleJumpSpeed * jump * heightScale);
            GetModule<Dash>().Configure(_dashSpeed * dash, _dashDuration, _dashCooldown);
        }

        public void ApplyDamage(DamageData damageData, Vector2 hitPoint, Vector2 hitDirection, Vector2 hitNormal)
        {
            float before = Health.CurrentHealth;
            Health.TakeDamage(damageData.DamageAmount);
            if (Mathf.Approximately(before, Health.CurrentHealth))
                return;

            Dash.CancelDash();
            Jumper.CancelJump();
            _apexHangRemaining = 0f;
            ApplyHitStun(_hitStunTime);

            if (damageData.DirectedKBForce != Vector2.zero)
                _body.linearVelocity = damageData.DirectedKBForce;

            if (Health.IsAlive)
                RunInvincible().Forget();
        }

        protected override void InitializeModules()
        {
            base.InitializeModules();
            Health = GetModule<IHealth>();
            CameraTarget = GetComponentInChildren<CamTargetDriver>().transform;
        }

        private bool CheckGrounded()
        {
            foreach (Collider2D bodyCollider in _bodyColliders)
            {
                if (!bodyCollider.enabled || bodyCollider.isTrigger ||
                    bodyCollider.attachedRigidbody != _body)
                    continue;

                int count = bodyCollider.Cast(Vector2.down, _groundFilter, _groundHits,
                    _groundCheckDistance);
                for (int i = 0; i < count; i++)
                {
                    if (_groundHits[i].rigidbody != _body && _groundHits[i].normal.y > .5f)
                        return true;
                }
            }
            return false;
        }

        private void HandleJump()
        {
            if (HasExternalController) return;
            SetJump();
        }

        private void HandleJumpRelease()
        {
            if (HasExternalController) return;
            ReleaseJump();
        }

        private void HandleDash()
        {
            if (HasExternalController) return;
            SetMove(MoveDirection);
            SetDash();
        }

        private async UniTaskVoid RunInvincible()
        {
            Health.CanIStateGetDamaged = false;
            await UniTask.WaitForSeconds(_invincibleTime, cancellationToken: _destroyToken);
            Health.CanIStateGetDamaged = true;
        }
    }
}
