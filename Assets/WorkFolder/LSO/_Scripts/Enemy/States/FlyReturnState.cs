using DevLib.FsmSystem.Runtime;
using UnityEngine;
using WorkFolder.LSO._Scripts.Enemy.Data;
using WorkFolder.LSO._Scripts.Enemy.Interfaces;
using EnemyBase = WorkFolder.LSO._Scripts.Enemy.Enemy;

namespace WorkFolder.LSO._Scripts.Enemy.States
{
    public sealed class FlyReturnState : AbstractState
    {
        private readonly EnemyBase _enemy;
        private readonly IVerticalMover _verticalMover;

        public FlyReturnState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _enemy = owner.GetComponent<EnemyBase>();
            _verticalMover = _enemy.GetModule<IVerticalMover>();
        }

        public override void Enter() => _enemy.Renderer.RenderClip(_stateSO.animHash.HashValue);

        protected override bool OnUpdate()
        {
            if (_enemy.Sensor.HasTarget)
            {
                _enemy.ChangeState(EnemyStateType.Detect);
                return true;
            }

            Vector2 offset = _enemy.ToHome;
            float step = Mathf.Max(Time.deltaTime, Time.fixedDeltaTime);
            float reach = Mathf.Max(0.05f, _enemy.Data.moveSpeed * step);
            if (offset.sqrMagnitude <= reach * reach)
            {
                _enemy.ChangeState(EnemyStateType.Idle);
                return true;
            }

            _enemy.Renderer.SetMovementDirection(offset);
            float direction = Mathf.Abs(offset.x) < 0.01f ? 0f : Mathf.Sign(offset.x);
            float vertical = Mathf.Abs(offset.y) < 0.01f ? 0f : Mathf.Sign(offset.y);
            _enemy.Mover.MoveRigidbody(direction);
            _verticalMover.MoveVertical(vertical);
            return false;
        }

        public override void Exit() => _enemy.Mover.StopImplement();
    }
}
