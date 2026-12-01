using DevLib.FsmSystem.Runtime;
using UnityEngine;
using WorkFolder.LSO._Scripts.Enemy.Data;
using WorkFolder.LSO._Scripts.Enemy.Skills;
using EnemyBase = WorkFolder.LSO._Scripts.Enemy.Enemy;

namespace WorkFolder.LSO._Scripts.Enemy.States
{
    public sealed class RecoverState : AbstractState
    {
        private readonly EnemyBase _enemy;
        private float _timer;

        public RecoverState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _enemy = owner.GetComponent<EnemyBase>();
        }

        public override void Enter()
        {
            _timer = _enemy.SelectedSkill is EnemyLeapSkill leap ? leap.RecoverTime : _enemy.Rule.recoverTime;
            _enemy.Mover.StopImplement();
            _enemy.Renderer.RenderClip(_stateSO.animHash.HashValue);
        }

        protected override bool OnUpdate()
        {
            _timer -= Time.deltaTime;
            if (_timer > 0f)
                return false;

            _enemy.ChangeState(_enemy.SelectedSkill is EnemyLeapSkill ? EnemyStateType.Idle :
                _enemy.Sensor.HasTarget ? EnemyStateType.Chase : EnemyStateType.Return);
            return true;
        }
    }
}
