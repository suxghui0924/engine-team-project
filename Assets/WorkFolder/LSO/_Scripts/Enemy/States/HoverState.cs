using DevLib.FsmSystem.Runtime;
using UnityEngine;
using WorkFolder.LSO._Scripts.Enemy.Data;
using WorkFolder.LSO._Scripts.Enemy.Interfaces;
using EnemyBase = WorkFolder.LSO._Scripts.Enemy.Enemy;

namespace WorkFolder.LSO._Scripts.Enemy.States
{
    public sealed class HoverState : AbstractState
    {
        private const float MinWidth = 0.01f;
        private const float HeightGain = 2f;

        private readonly EnemyBase _enemy;
        private readonly PatrolArea _area;
        private readonly IVerticalMover _verticalMover;
        private readonly int _chaseHash;
        private float _direction;

        public HoverState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _enemy = owner.GetComponent<EnemyBase>();
            _area = owner.GetComponent<PatrolArea>();
            _verticalMover = _enemy.GetModule<IVerticalMover>();
            _chaseHash = _enemy.GetStateHash(EnemyStateType.Chase);
        }

        public override void Enter()
        {
            _direction = Mathf.Sign(_enemy.Renderer.FacingDirection.x);
            _enemy.Renderer.RenderClip(_stateSO.animHash.HashValue);
        }

        protected override bool OnUpdate()
        {
            if (_enemy.Sensor.HasTarget)
            {
                _enemy.ChangeState(EnemyStateType.Detect);
                return true;
            }

            float direction = 0f;
            if (_area.MaxX - _area.MinX > MinWidth)
            {
                float x = _enemy.transform.position.x;
                if ((_direction > 0f && x >= _area.MaxX) ||
                    (_direction < 0f && x <= _area.MinX) ||
                    _enemy.Sensor.HasWallAhead(_direction))
                    _direction = -_direction;

                direction = _direction;
            }

            _enemy.Renderer.SetMovementDirection(new Vector2(direction, 0f));
            _enemy.Mover.MoveRigidbody(direction);

            float height = _enemy.HomePos.y +
                           Mathf.Sin(Time.time * _enemy.Data.hoverSpeed) * _enemy.Data.hoverAmplitude;
            float vertical = Mathf.Clamp((height - _enemy.transform.position.y) * HeightGain, -1f, 1f);
            _verticalMover.MoveVertical(vertical);
            _enemy.Renderer.RenderClipIfNotPlaying(direction == 0f ? _stateSO.animHash.HashValue : _chaseHash);
            return false;
        }

        public override void Exit() => _enemy.Mover.StopImplement();
    }
}
