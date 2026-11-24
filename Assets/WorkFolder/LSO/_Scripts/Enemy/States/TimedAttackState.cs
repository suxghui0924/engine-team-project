using DevLib.FsmSystem.Runtime;
using SkillSystem;
using UnityEngine;
using WorkFolder.LSO._Scripts.Enemy.Data;
using EnemyBase = WorkFolder.LSO._Scripts.Enemy.Enemy;

namespace WorkFolder.LSO._Scripts.Enemy.States
{
    public sealed class TimedAttackState : AbstractState
    {
        private readonly EnemyBase _enemy;

        public TimedAttackState(GameObject owner, StateSO stateData) : base(owner, stateData)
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
            GameObject target = _enemy.Sensor.HasTarget ? _enemy.Sensor.Target.gameObject : null;
            if (!_enemy.SkillModule.TryFindUsableSkill(target, out ISkill skill))
                return false;

            _enemy.SelectSkill(skill);
            _enemy.ChangeState(EnemyStateType.Telegraph);
            return true;
        }

        public override void Exit() => _enemy.Mover.StopImplement();
    }
}
