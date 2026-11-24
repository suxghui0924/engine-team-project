using DevLib.ModuleSystem;
using UnityEngine;
using WorkFolder.LSO._Scripts.Enemy.Data;
using WorkFolder.LSO._Scripts.Enemy.Interfaces;
using WorkFolder.SUH._Scripts.Agent.Interface;
using EnemyBase = WorkFolder.LSO._Scripts.Enemy.Enemy;

namespace WorkFolder.LSO._Scripts.Enemy.Modules
{
    public sealed class HoverFlightMover : MonoModule, IMover, IVerticalMover, IAfterInitModule
    {
        private Rigidbody2D _body;
        private EnemyBase _enemy;
        private float _gravity;
        private float _flyTimer;
        private bool _possessed;

        public Vector2 Velocity => _body.linearVelocity;

        private void FixedUpdate()
        {
            if (_enemy.State == EnemyStateType.Launched)
                return;

            if (!_enemy.IsPossessed)
            {
                _possessed = false;
                _body.gravityScale = 0f;
                return;
            }

            if (!_possessed)
            {
                _possessed = true;
                _flyTimer = _enemy.Data.flyTime;
            }

            if (_flyTimer <= 0f)
            {
                _body.gravityScale = _gravity;
                return;
            }

            _body.gravityScale = 0f;
            Vector2 velocity = _body.linearVelocity;
            velocity.y = 0f;
            _body.linearVelocity = velocity;
            _flyTimer = Mathf.Max(0f, _flyTimer - Time.fixedDeltaTime);
        }

        private void OnDestroy() => _enemy.Respawned -= HandleRespawned;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _body = owner.GetComponent<Rigidbody2D>();
            _gravity = _body.gravityScale;
            _body.gravityScale = 0f;
        }

        public void AfterInit()
        {
            _enemy = (EnemyBase)Owner;
            _enemy.Respawned += HandleRespawned;
        }

        public void MoveRigidbody(float direction)
        {
            float speed = _enemy.Data.moveSpeed;
            if (_enemy.IsPossessed)
            {
                float flyTime = _possessed ? _flyTimer : _enemy.Data.flyTime;
                speed = flyTime > 0f ? _enemy.Data.possessSpeed : _enemy.Data.walkSpeed;
            }

            Vector2 velocity = _body.linearVelocity;
            velocity.x = Mathf.Clamp(direction, -1f, 1f) * speed;
            _body.linearVelocity = velocity;
        }

        public void MoveVertical(float direction)
        {
            if (_enemy.IsPossessed)
                return;

            Vector2 velocity = _body.linearVelocity;
            velocity.y = Mathf.Clamp(direction, -1f, 1f) * _enemy.Data.moveSpeed;
            _body.linearVelocity = velocity;
        }

        public void StopImplement()
        {
            Vector2 velocity = _body.linearVelocity;
            _body.linearVelocity = _enemy.IsPossessed ? new Vector2(0f, velocity.y) : Vector2.zero;
        }

        private void HandleRespawned()
        {
            _flyTimer = 0f;
            _possessed = false;
            _body.gravityScale = 0f;
            _body.linearVelocity = Vector2.zero;
        }
    }
}
