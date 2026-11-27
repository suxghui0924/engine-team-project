using DevLib.FsmSystem.Runtime;
using UnityEngine;
using EnemyBase = WorkFolder.LSO._Scripts.Enemy.Enemy;

namespace WorkFolder.LSO._Scripts.Enemy.States
{
    public sealed class PossessedState : AbstractState
    {
        private readonly EnemyBase _enemy;

        public PossessedState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _enemy = owner.GetComponent<EnemyBase>();
        }

        public override void Enter()
        {
            if (!_enemy.Data.keepMomentum)
                _enemy.Mover.StopImplement();
            if (_enemy.SkillModule.CurrentSkill is { IsUsing: true } activeSkill)
                activeSkill.StopSkill();
        }
    }
}
