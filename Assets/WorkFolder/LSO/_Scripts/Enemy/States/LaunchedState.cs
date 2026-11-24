using DevLib.FsmSystem.Runtime;
using UnityEngine;
using EnemyBase = WorkFolder.LSO._Scripts.Enemy.Enemy;

namespace WorkFolder.LSO._Scripts.Enemy.States
{
    public sealed class LaunchedState : AbstractState
    {
        private readonly EnemyBase _enemy;

        public LaunchedState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _enemy = owner.GetComponent<EnemyBase>();
        }

        public override void Enter()
        {
            if (_enemy.SkillModule.CurrentSkill is { IsUsing: true } activeSkill)
                activeSkill.StopSkill();

            _enemy.Renderer.RenderClip(_stateSO.animHash.HashValue);
        }

        protected override bool OnUpdate() => false;
    }
}
