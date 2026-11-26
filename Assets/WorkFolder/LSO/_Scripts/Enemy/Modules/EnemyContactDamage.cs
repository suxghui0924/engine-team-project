using System.Collections.Generic;
using CombatSystem;
using DevLib.ModuleSystem;
using UnityEngine;
using WorkFolder.LSO._Scripts.Enemy.Data;
using EnemyBase = WorkFolder.LSO._Scripts.Enemy.Enemy;

namespace WorkFolder.LSO._Scripts.Enemy.Modules
{
    public sealed class EnemyContactDamage : MonoModule, IAfterInitModule
    {
        [SerializeField] private Collider2D body;

        private readonly List<Collider2D> _hits = new();
        private EnemyBase _enemy;

        private void FixedUpdate()
        {
            if (_enemy.IsPossessed || _enemy.IsEmpty || _enemy.State == EnemyStateType.Launched || _enemy.Data.contactDamage <= 0f)
                return;

            Bounds bounds = body.bounds;
            Vector2 origin = bounds.center;
            Physics2D.OverlapBox(origin, bounds.size, 0f, _enemy.HitFilter, _hits);
            DamageData damageData = new()
            {
                Dealer = _enemy,
                DamageAmount = _enemy.Data.contactDamage,
                DirectedKBForce = Vector2.zero,
                IsCritical = false
            };

            foreach (Collider2D hit in _hits)
            {
                Bounds hitBounds = hit.bounds;
                float width = Mathf.Min(bounds.max.x, hitBounds.max.x) - Mathf.Max(bounds.min.x, hitBounds.min.x);
                float height = Mathf.Min(bounds.max.y, hitBounds.max.y) - Mathf.Max(bounds.min.y, hitBounds.min.y);
                if (width <= _enemy.Rule.contactOverlap || height <= _enemy.Rule.contactOverlap)
                    continue;

                IDamageable damageable = hit.GetComponentInParent<IDamageable>();
                if (ReferenceEquals(damageable, _enemy))
                    continue;

                Vector2 direction = ((Vector2)hit.bounds.center - origin).normalized;
                damageable.ApplyDamage(damageData, hit.ClosestPoint(origin), direction, -direction);
            }
        }

        public void AfterInit() => _enemy = (EnemyBase)Owner;
    }
}
