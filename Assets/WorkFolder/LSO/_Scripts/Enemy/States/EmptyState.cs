using DevLib.FsmSystem.Runtime;
using UnityEngine;
using WorkFolder.LSO._Scripts.Enemy.Data;
using EnemyBase = WorkFolder.LSO._Scripts.Enemy.Enemy;

namespace WorkFolder.LSO._Scripts.Enemy.States
{
    public sealed class EmptyState : AbstractState
    {
        private readonly EnemyBase _enemy;
        private float _timer;

        public EmptyState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _enemy = owner.GetComponent<EnemyBase>();
        }

        public override void Enter()
        {
            _timer = _enemy.Rule.emptyBodyTime;
            _enemy.Mover.StopImplement();
            _enemy.Renderer.RenderClip(_stateSO.animHash.HashValue);
        }

        protected override bool OnUpdate()
        {
            _timer -= Time.deltaTime;
            if (_timer > 0f)
                return false;

            _enemy.ChangeState(EnemyStateType.Detect);
            return true;
        }
    }
}
