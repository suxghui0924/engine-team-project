using DevLib.FsmSystem.Runtime;
using UnityEngine;
using WorkFolder.LSO._Scripts.Enemy.Data;
using EnemyBase = WorkFolder.LSO._Scripts.Enemy.Enemy;

namespace WorkFolder.LSO._Scripts.Enemy.States
{
    public sealed class AttackState : AbstractState
    {
        private readonly EnemyBase _enemy;
        private float _timer;

        public AttackState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _enemy = owner.GetComponent<EnemyBase>();
        }

        public override void Enter()
        {
            GameObject target = _enemy.Sensor.HasTarget ? _enemy.Sensor.Target.gameObject : null;
            if (!_enemy.SelectedSkill.CanUseSkill(target))
            {
                _enemy.ChangeState(EnemyStateType.Recover);
                return;
            }

            _timer = _enemy.Rule.attackTimeout;
            _enemy.Mover.StopImplement();
            _enemy.SkillModule.OnSkillEnd += HandleSkillEnd;
            _enemy.SkillModule.UseSkill(_enemy.SelectedSkill.SkillData.skillIdHash, target);
        }

        protected override bool OnUpdate()
        {
            _timer -= Time.deltaTime;
            if (_timer <= 0f)
            {
                _enemy.ChangeState(EnemyStateType.Recover);
                return true;
            }

            return false;
        }

        public override void Exit()
        {
            _enemy.SkillModule.OnSkillEnd -= HandleSkillEnd;
            if (_enemy.SkillModule.CurrentSkill is { IsUsing: true } activeSkill)
                activeSkill.StopSkill();
        }

        private void HandleSkillEnd(int skillId)
        {
            if (skillId == _enemy.SelectedSkill.SkillData.skillIdHash)
                _enemy.ChangeState(EnemyStateType.Recover);
        }
    }
}
