using DevLib.FsmSystem.Runtime;
using UnityEngine;
using WorkFolder.LSO._Scripts.Enemy.Data;
using EnemyBase = WorkFolder.LSO._Scripts.Enemy.Enemy;

namespace WorkFolder.LSO._Scripts.Enemy.States
{
    public sealed class IdleState : AbstractState
    {
        private readonly EnemyBase _enemy;

        public IdleState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _enemy = owner.GetComponent<EnemyBase>();
        }

        public override void Enter()
        {
            _enemy.Mover.StopImplement();
            _enemy.Renderer.RenderClip(_stateSO.animHash.HashValue);
        }

        protected override bool OnUpdate()
        {
            if (_enemy.PossessLocked || !_enemy.Sensor.HasTarget)
                return false;

            _enemy.ChangeState(EnemyStateType.Detect);
            return true;
        }
    }
}
