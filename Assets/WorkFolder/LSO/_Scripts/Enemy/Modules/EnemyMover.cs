using DevLib.ModuleSystem;
using UnityEngine;
using WorkFolder.LSO._Scripts.Enemy.Interfaces;
using WorkFolder.SUH._Scripts.Agent.Interface;
using EnemyBase = WorkFolder.LSO._Scripts.Enemy.Enemy;

namespace WorkFolder.LSO._Scripts.Enemy.Modules
{
    public sealed class EnemyMover : MonoModule, IMover, IEnemyJumper, IAfterInitModule
    {
        private Rigidbody2D _body;
        private EnemyBase _enemy;
        private float _speed;
        private float _jumpPower;

        public Vector2 Velocity => _body.linearVelocity;
        public float EffectScale { get; set; } = 1f;
        private float MoveScale => EffectScale * (_enemy.IsPossessed ? _enemy.Data.possessedSpeedScale : 1f);
        
        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _body = owner.GetComponent<Rigidbody2D>();
        }

        public void AfterInit()
        {
            _enemy = (EnemyBase)Owner;
            _speed = _enemy.Data.moveSpeed;
            _jumpPower = _enemy.Data.jumpPower;
        }

        public void MoveRigidbody(float direction)
        {
            Vector2 velocity = _body.linearVelocity;
            velocity.x = Mathf.Clamp(direction, -1f, 1f) * _speed * MoveScale;
            _body.linearVelocity = velocity;
        }

        public void Jump()
        {
            Vector2 velocity = _body.linearVelocity;
            velocity.y = _jumpPower * MoveScale;
            _body.linearVelocity = velocity;
        }

        public void Dash(float direction, float power)
        {
            if (Mathf.Abs(direction) < 0.01f)
                return;

            Vector2 velocity = _body.linearVelocity;
            velocity.x = Mathf.Sign(direction) * power;
            _body.linearVelocity = velocity;
        }

        public void StopImplement() => MoveRigidbody(0f);
    }
}
