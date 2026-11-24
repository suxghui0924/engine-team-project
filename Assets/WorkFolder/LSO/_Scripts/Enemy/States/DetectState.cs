using DevLib.FsmSystem.Runtime;
using UnityEngine;
using WorkFolder.LSO._Scripts.Enemy.Data;
using EnemyBase = WorkFolder.LSO._Scripts.Enemy.Enemy;

namespace WorkFolder.LSO._Scripts.Enemy.States
{
    public sealed class DetectState : AbstractState
    {
        private readonly EnemyBase _enemy;
        private float _timer = 2f;

        public DetectState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _enemy = owner.GetComponent<EnemyBase>();
        }

        public override void Enter()
        {
            _timer = _enemy.Rule.detectDelay;
            _enemy.Mover.StopImplement();
            _enemy.Renderer.RenderClip(_stateSO.animHash.HashValue);
            if (_enemy.Sensor.HasTarget)
                _enemy.Renderer.SetMovementDirection(_enemy.ToTarget);
        }

        protected override bool OnUpdate()
        {
            _timer -= Time.deltaTime;
            if (_timer > 0f)
                return false;

            _enemy.ChangeState(_enemy.Sensor.HasTarget ? EnemyStateType.Chase : EnemyStateType.Return);
            return true;
        }
    }
}
