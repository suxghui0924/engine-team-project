using DevLib.FsmSystem.Runtime;
using UnityEngine;
using WorkFolder.LSO._Scripts.Enemy.Data;
using EnemyBase = WorkFolder.LSO._Scripts.Enemy.Enemy;

namespace WorkFolder.LSO._Scripts.Enemy.States
{
    public sealed class PatrolState : AbstractState
    {
        private const float MinWidth = 0.01f;

        private readonly EnemyBase _enemy;
        private readonly PatrolArea _area;
        private readonly int _chaseHash;
        private float _direction;

        public PatrolState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _enemy = owner.GetComponent<EnemyBase>();
            _area = owner.GetComponent<PatrolArea>();
            _chaseHash = _enemy.GetStateHash(EnemyStateType.Chase);
        }

        public override void Enter()
        {
            _direction = Mathf.Sign(_enemy.Renderer.FacingDirection.x);
            _enemy.Renderer.RenderClip(_stateSO.animHash.HashValue);
        }

        protected override bool OnUpdate()
        {
            if (!_enemy.PossessLocked && _enemy.Sensor.HasTarget)
            {
                _enemy.ChangeState(EnemyStateType.Detect);
                return true;
            }

            if (_area.MaxX - _area.MinX <= MinWidth)
            {
                _enemy.Mover.StopImplement();
                _enemy.Renderer.RenderClipIfNotPlaying(_stateSO.animHash.HashValue);
                return false;
            }

            float x = _enemy.transform.position.x;
            if ((_direction > 0f && x >= _area.MaxX) ||
                (_direction < 0f && x <= _area.MinX) ||
                _enemy.Sensor.HasWallAhead(_direction) ||
                !_enemy.Sensor.HasGroundAhead(_direction))
                _direction = -_direction;

            _enemy.Renderer.SetMovementDirection(new Vector2(_direction, 0f));
            _enemy.Mover.MoveRigidbody(_direction);
            _enemy.Renderer.RenderClipIfNotPlaying(_chaseHash);
            return false;
        }

        public override void Exit() => _enemy.Mover.StopImplement();
    }
}
