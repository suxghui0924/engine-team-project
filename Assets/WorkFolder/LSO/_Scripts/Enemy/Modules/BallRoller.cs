using System.Collections.Generic;
using DevLib.ModuleSystem;
using UnityEngine;
using WorkFolder.LSO._Scripts.Enemy.Data;
using WorkFolder.LSO._Scripts.Enemy.Interfaces;
using EnemyBase = WorkFolder.LSO._Scripts.Enemy.Enemy;

namespace WorkFolder.LSO._Scripts.Enemy.Modules
{
    public sealed class BallRoller : MonoModule, IAfterInitModule, ILaunchReceiver
    {
        [SerializeField] private float rollSpeed = 15.625f;
        [SerializeField] private float rollTime = 1.2f;

        private readonly HashSet<EnemyBase> _hitEnemies = new();
        private EnemyBase _enemy;
        private Rigidbody2D _body;
        private float _speed;
        private float _timer;

        private void FixedUpdate()
        {
            if (_enemy.State != EnemyStateType.Roll || _enemy.IsPossessed)
                return;

            _timer -= Time.fixedDeltaTime;
            if (_timer <= 0f || _enemy.Launcher.HasWall(new Vector2(_speed, 0f)))
            {
                _body.linearVelocity = new Vector2(0f, _body.linearVelocity.y);
                _enemy.ChangeState(_enemy.DefaultState);
                return;
            }

            _body.linearVelocity = new Vector2(_speed, _body.linearVelocity.y);
            _enemy.Launcher.HitEnemies(_body.linearVelocity, _hitEnemies);
        }

        public void AfterInit()
        {
            _enemy = (EnemyBase)Owner;
            _body = _enemy.GetComponent<Rigidbody2D>();
        }

        public bool Receive(EnemyBase from, Vector2 velocity)
        {
            _enemy.Launcher.StopLaunch();
            _enemy.ChangeState(EnemyStateType.Roll);
            _speed = Mathf.Sign(velocity.x) * rollSpeed;
            _timer = rollTime;
            _hitEnemies.Clear();
            _hitEnemies.Add(from);
            _body.linearVelocity = new Vector2(_speed, _body.linearVelocity.y);
            _enemy.HandleKnockedOut();
            return false;
        }
    }
}
