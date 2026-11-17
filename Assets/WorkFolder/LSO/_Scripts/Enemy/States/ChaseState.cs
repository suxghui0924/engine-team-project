using DevLib.FsmSystem.Runtime;
using SkillSystem;
using UnityEngine;
using WorkFolder.LSO._Scripts.Enemy.Data;
using EnemyBase = WorkFolder.LSO._Scripts.Enemy.Enemy;

namespace WorkFolder.LSO._Scripts.Enemy.States
{
    public sealed class ChaseState : AbstractState
    {
        private readonly EnemyBase _enemy;
        private readonly int _idleHash;

        public ChaseState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _enemy = owner.GetComponent<EnemyBase>();
            _idleHash = _enemy.GetStateHash(EnemyStateType.Idle);
        }

        public override void Enter() => _enemy.Renderer.RenderClip(_stateSO.animHash.HashValue);

        protected override bool OnUpdate()
        {
            if (!_enemy.Sensor.HasTarget)
            {
                _enemy.ChangeState(EnemyStateType.Return);
                return true;
            }

            Transform target = _enemy.Sensor.Target;
            Vector2 offset = _enemy.ToTarget;
            _enemy.Renderer.SetMovementDirection(offset);

            float stopDistance = Mathf.Max(0f, _enemy.Data.attackRange - _enemy.Data.attackOffset);
            float range = stopDistance * stopDistance;
            if (offset.sqrMagnitude <= range)
            {
                _enemy.Mover.StopImplement();
                _enemy.Renderer.RenderClipIfNotPlaying(_idleHash);
                if (!_enemy.SkillModule.TryFindUsableSkill(target.gameObject, out ISkill usable))
                    return false;

                _enemy.SelectSkill(usable);
                _enemy.ChangeState(EnemyStateType.Telegraph);
                return true;
            }

            float direction = Mathf.Abs(offset.x) < 0.01f ? 0f : Mathf.Sign(offset.x);
            if (!_enemy.Sensor.HasGroundAhead(direction))
                direction = 0f;

            _enemy.Mover.MoveRigidbody(direction);
            _enemy.Renderer.RenderClipIfNotPlaying(_stateSO.animHash.HashValue);
            return false;
        }

        public override void Exit() => _enemy.Mover.StopImplement();
    }
}
