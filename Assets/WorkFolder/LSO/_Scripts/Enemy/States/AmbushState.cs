using DevLib.FsmSystem.Runtime;
using SkillSystem;
using UnityEngine;
using WorkFolder.LSO._Scripts.Enemy.Data;
using EnemyBase = WorkFolder.LSO._Scripts.Enemy.Enemy;

namespace WorkFolder.LSO._Scripts.Enemy.States
{
    public sealed class AmbushState : AbstractState
    {
        private readonly EnemyBase _enemy;

        public AmbushState(GameObject owner, StateSO stateData) : base(owner, stateData)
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
            if (!_enemy.Sensor.HasTarget)
                return false;

            if (!_enemy.SkillModule.TryFindUsableSkill(_enemy.Sensor.Target.gameObject, out ISkill skill))
                return false;

            _enemy.SelectSkill(skill);
            _enemy.ChangeState(EnemyStateType.Telegraph);
            return true;
        }

        public override void Exit() => _enemy.Mover.StopImplement();
    }
}
