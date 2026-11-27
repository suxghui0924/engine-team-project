using System.Collections.Generic;
using DevLib.ModuleSystem;
using UnityEngine;
using WorkFolder.LSO._Scripts.Enemy.Data;
using WorkFolder.LSO._Scripts.Enemy.Interfaces;
using EnemyBase = WorkFolder.LSO._Scripts.Enemy.Enemy;

namespace WorkFolder.LSO._Scripts.Enemy.Modules
{
    public sealed class EnemyLauncher : MonoModule, IAfterInitModule
    {
        [SerializeField] private LayerMask wallMask = 1 << 6;

        private readonly List<RaycastHit2D> _walls = new();
        private readonly List<Collider2D> _hits = new();
        private readonly HashSet<EnemyBase> _hitEnemies = new();
        private EnemyBase _enemy;
        private Rigidbody2D _body;
        private Collider2D _collider;
        private Collider2D _bodyCollider;
        private ContactFilter2D _wallFilter;
        private ContactFilter2D _enemyFilter;
        private Vector2 _velocity;
        private float _remainTime;
        private float _gravity;
        private int _bounces;

        public Bounds BodyBounds => _bodyCollider.bounds;

        public void StopLaunch()
        {
            _body.gravityScale = _gravity;
            _body.linearVelocity = Vector2.zero;
            _velocity = Vector2.zero;
            _remainTime = 0f;
        }

        private void FixedUpdate()
        {
            if (_enemy.State != EnemyStateType.Launched)
                return;

            if (!CheckWall() || !HitEnemies(_velocity, _hitEnemies))
                return;

            _body.linearVelocity = _velocity;
            _remainTime -= Time.fixedDeltaTime;
            if (_remainTime <= 0f)
                _enemy.Kill();
        }

        private void OnDestroy() => _enemy.Respawned -= HandleRespawned;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _body = owner.GetComponent<Rigidbody2D>();
            _collider = owner.GetComponent<Collider2D>();
            foreach (Collider2D part in owner.GetComponentsInChildren<Collider2D>())
                if (!part.isTrigger)
                    _bodyCollider = part;
        }

        public void AfterInit()
        {
            _enemy = (EnemyBase)Owner;
            _gravity = _body.gravityScale;
            _wallFilter.SetLayerMask(wallMask);
            _wallFilter.useTriggers = false;
            _enemyFilter.SetLayerMask(_enemy.Rule.enemyMask);
            _enemyFilter.useTriggers = true;
            _enemy.Respawned += HandleRespawned;
        }

        public void Launch(Vector2 velocity, float time)
        {
            if (_enemy.State == EnemyStateType.Launched)
                return;

            _enemy.IsTransported = false;
            _enemy.ChangeState(EnemyStateType.Launched);
            _gravity = _body.gravityScale;
            _body.gravityScale = 0f;
            _velocity = velocity;
            _remainTime = time;
            _bounces = 0;
            _hitEnemies.Clear();
            _body.linearVelocity = _velocity;
            _enemy.HandleKnockedOut();
        }

        private bool CheckWall()
        {
            float distance = _velocity.magnitude * Time.fixedDeltaTime;
            if (_bodyCollider.Cast(_velocity.normalized, _wallFilter, _walls, distance) == 0)
                return true;

            foreach (RaycastHit2D wall in _walls)
            {
                if (Vector2.Dot(_velocity, wall.normal) >= 0f)
                    continue;

                if (_enemy.Data.explodeOnHit)
                {
                    _enemy.Explode();
                    return false;
                }

                if (wall.collider.TryGetComponent<BounceWall>(out _) && _bounces < _enemy.Rule.maxBounce)
                {
                    _velocity = Vector2.Reflect(_velocity, wall.normal);
                    _remainTime += _enemy.Rule.bounceTime;
                    _bounces++;
                    return true;
                }

                _enemy.Kill();
                return false;
            }

            return true;
        }

        public bool HasWall(Vector2 velocity)
        {
            _bodyCollider.Cast(velocity.normalized, _wallFilter, _walls,
                velocity.magnitude * Time.fixedDeltaTime);
            foreach (RaycastHit2D wall in _walls)
                if (Vector2.Dot(velocity, wall.normal) < 0f)
                    return true;

            return false;
        }

        public bool HitEnemies(Vector2 velocity, HashSet<EnemyBase> hitEnemies)
        {
            Bounds bounds = _collider.bounds;
            bounds.Expand(_enemy.Rule.hitPadding * 2f);
            Physics2D.OverlapBox(bounds.center, bounds.size, 0f, _enemyFilter, _hits);

            foreach (Collider2D hit in _hits)
            {
                EnemyBase target = hit.GetComponentInParent<EnemyBase>();
                if (ReferenceEquals(target, _enemy) || target.IsPossessed || !hitEnemies.Add(target))
                    continue;

                if (_enemy.Data.explodeOnHit)
                {
                    _enemy.Explode();
                    return false;
                }

                if (target.Blocks(velocity))
                {
                    _enemy.Kill();
                    return false;
                }

                Vector2 hitSpeed = velocity * _enemy.Rule.hitSpeedScale;
                if (target.LaunchReceiver is ILaunchReceiver receiver)
                {
                    if (receiver.Receive(_enemy, hitSpeed))
                        return false;
                    continue;
                }

                target.Launcher.Launch(hitSpeed, _enemy.Rule.hitFlyTime);
            }

            return true;
        }

        private void HandleRespawned()
        {
            _velocity = Vector2.zero;
            _remainTime = 0f;
            _bounces = 0;
            _hitEnemies.Clear();
            _body.linearVelocity = Vector2.zero;
            _body.gravityScale = _gravity;
        }
    }
}
