using DevLib.FsmSystem.Runtime;
using UnityEngine;
using EnemyBase = WorkFolder.LSO._Scripts.Enemy.Enemy;

namespace WorkFolder.LSO._Scripts.Enemy.States
{
    public sealed class RollState : AbstractState
    {
        private const float Speed = 12.5f;
        private const float EdgeReach = 1f;

        private readonly EnemyBase _enemy;
        private readonly Rigidbody2D _body;
        private float _direction;

        public RollState(GameObject owner, StateSO stateData) : base(owner, stateData)
        {
            _enemy = owner.GetComponent<EnemyBase>();
            _body = owner.GetComponent<Rigidbody2D>();
        }

        public override void Enter()
        {
            _direction = Mathf.Sign(_enemy.Renderer.FacingDirection.x);
            _enemy.Renderer.RenderClip(_stateSO.animHash.HashValue);
        }

        protected override bool OnUpdate()
        {
            Bounds bounds = _enemy.Launcher.BodyBounds;
            Vector2 edge = new(bounds.center.x + _direction * EdgeReach, bounds.min.y + .05f);
            LayerMask ground = Physics2D.GetLayerCollisionMask(_enemy.gameObject.layer);
            if (_enemy.Sensor.HasWallAhead(_direction) || !Physics2D.Raycast(edge, Vector2.down, .1f, ground))
                _direction = -_direction;

            _enemy.Renderer.SetMovementDirection(new Vector2(_direction, 0f));
            _body.linearVelocity = new Vector2(_direction * Speed, _body.linearVelocity.y);
            return false;
        }

        public override void Exit() => _enemy.Mover.StopImplement();
    }
}
