using DevLib.FsmSystem.Runtime;
using UnityEngine;
using WorkFolder.LSO._Scripts.Enemy.Data;
using EnemyBase = WorkFolder.LSO._Scripts.Enemy.Enemy;

namespace WorkFolder.LSO._Scripts.Enemy.States
{
    public sealed class EmptyState : AbstractState
    {
        private readonly EnemyBase _enemy;

        public EmptyState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _enemy = owner.GetComponent<EnemyBase>();
        }

        public override void Enter()
        {
            _enemy.Mover.StopImplement();
            _enemy.Sensor.ClearTarget();
            _enemy.Renderer.RenderClip(_stateSO.animHash.HashValue);
        }

    }
}
