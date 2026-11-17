using DevLib.ModuleSystem;
using UnityEngine;
using WorkFolder.LSO._Scripts.Enemy.Interfaces;
using WorkFolder.SUH._Scripts.Agent.Interface;
using EnemyBase = WorkFolder.LSO._Scripts.Enemy.Enemy;

namespace WorkFolder.LSO._Scripts.Enemy.Modules
{
    public sealed class GlideMover : MonoModule, IMover, IEnemyJumper, IVerticalMover, IAfterInitModule
    {
        [SerializeField] private LayerMask hazardMask = 1 << 11;
        [SerializeField] private float glideScale = 1f;

        private Rigidbody2D _body;
        private EnemyBase _enemy;
        private float _speed;
        private float _minHeight;
        private float _jumpPower;

        public Vector2 Velocity => _body.linearVelocity;
        private float MoveScale => _enemy.IsPossessed ? _enemy.Data.possessedSpeedScale : 1f;

        private void FixedUpdate()
        {
            if (!_enemy.IsPossessed)
            {
                _body.gravityScale = 0f;
                return;
            }

            _body.gravityScale = _body.linearVelocity.y < 0f ? glideScale : 1f;
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (!isActiveAndEnabled)
                return;

            Vector2 origin = GetComponentInParent<EnemyBase>().transform.position;
            float height = GetComponentInParent<EnemyBase>().Data.minFlyHeight;
            Gizmos.color = Color.magenta;
            Gizmos.DrawLine(origin, origin + Vector2.down * height);
        }
#endif

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _body = owner.GetComponent<Rigidbody2D>();
        }

        public void AfterInit()
        {
            _enemy = (EnemyBase)Owner;
            _speed = _enemy.Data.moveSpeed;
            _minHeight = _enemy.Data.minFlyHeight;
            _jumpPower = _enemy.Data.jumpPower;
        }

        public void MoveRigidbody(float direction)
        {
            Vector2 velocity = _body.linearVelocity;
            velocity.x = Mathf.Clamp(direction, -1f, 1f) * _speed * MoveScale;
            _body.linearVelocity = velocity;
        }

        public void MoveVertical(float direction)
        {
            float target = Mathf.Clamp(direction, -1f, 1f);
            if (target < 0f && !_enemy.IsPossessed && !HasClearance())
                target = 0f;

            Vector2 velocity = _body.linearVelocity;
            velocity.y = target * _speed * MoveScale;
            _body.linearVelocity = velocity;
        }

        public void Jump()
        {
            Vector2 velocity = _body.linearVelocity;
            velocity.y = _jumpPower;
            _body.linearVelocity = velocity;
        }

        public void StopImplement()
        {
            Vector2 velocity = _body.linearVelocity;
            _body.linearVelocity = _enemy.IsPossessed ? new Vector2(0f, velocity.y) : Vector2.zero;
        }

        private bool HasClearance() =>
            !Physics2D.Raycast(Owner.transform.position, Vector2.down, _minHeight, hazardMask);
    }
}
