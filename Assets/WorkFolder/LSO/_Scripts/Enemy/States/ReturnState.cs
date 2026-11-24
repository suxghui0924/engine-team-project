using DevLib.FsmSystem.Runtime;
using UnityEngine;
using WorkFolder.LSO._Scripts.Enemy.Data;
using EnemyBase = WorkFolder.LSO._Scripts.Enemy.Enemy;

namespace WorkFolder.LSO._Scripts.Enemy.States
{
    public sealed class ReturnState : AbstractState
    {
        private readonly EnemyBase _enemy;

        public ReturnState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _enemy = owner.GetComponent<EnemyBase>();
        }

        public override void Enter() => _enemy.Renderer.RenderClip(_stateSO.animHash.HashValue);

        protected override bool OnUpdate()
        {
            if (_enemy.Sensor.HasTarget)
            {
                _enemy.ChangeState(EnemyStateType.Detect);
                return true;
            }

            float offset = _enemy.ToHome.x;
            float step = Mathf.Max(Time.deltaTime, Time.fixedDeltaTime);
            float reach = Mathf.Max(0.05f, _enemy.Data.moveSpeed * step);
            if (Mathf.Abs(offset) <= reach)
            {
                _enemy.ChangeState(EnemyStateType.Idle);
                return true;
            }

            _enemy.Renderer.SetMovementDirection(new Vector2(offset, 0f));
            float direction = Mathf.Sign(offset);
            _enemy.Mover.MoveRigidbody(_enemy.Sensor.HasGroundAhead(direction) ? direction : 0f);
            return false;
        }

        public override void Exit() => _enemy.Mover.StopImplement();
    }
}
