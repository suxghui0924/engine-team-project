using System.Collections.Generic;
using CombatSystem;
using UnityEngine;
using EnemyBase = WorkFolder.LSO._Scripts.Enemy.Enemy;

namespace WorkFolder.LSO._Scripts.Enemy.Skills
{
    public sealed class EnemyDamageCaster : AbstractDamageCaster
    {
        [SerializeField] private ContactFilter2D possessedFilter;
        [SerializeField] private Vector2 castSize;
        [SerializeField] private float castOffset;

        private readonly HashSet<IDamageable> _castHits = new();
        private readonly HashSet<IDamageable> _sweepHits = new();
        private Vector2 _direction = Vector2.right;

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Vector2 center = (Vector2)transform.position + _direction * castOffset;
            Gizmos.DrawWireCube(center, castSize);
        }
#endif

        public override bool CastDamage(float damage, Vector2 direction, float kbForce) =>
            CastDamage(damage, direction, kbForce, 1f);

        public bool CastDamage(float damage, Vector2 direction, float kbForce, float sizeScale)
        {
            _castHits.Clear();
            return HitTargets(damage, direction, kbForce, sizeScale, _castHits);
        }

        public void BeginSweep() => _sweepHits.Clear();

        public bool Sweep(float damage, Vector2 direction, float kbForce, float sizeScale = 1f) =>
            HitTargets(damage, direction, kbForce, sizeScale, _sweepHits);

        private bool HitTargets(float damage, Vector2 direction, float kbForce, float sizeScale,
            HashSet<IDamageable> hitTargets)
        {
            EnemyBase enemy = (EnemyBase)Owner;
            ContactFilter2D filter = enemy.IsPossessed ? possessedFilter : contactFilter;
            _direction = direction.normalized;
            Vector2 center = (Vector2)transform.position + _direction * castOffset;
            int hitCount = Physics2D.OverlapBox(center, castSize * sizeScale, 0f, filter, _hitResult);
            bool didHit = false;
            DamageData damageData = new()
            {
                Dealer = Owner,
                DamageAmount = damage,
                DirectedKBForce = _direction * kbForce,
                IsCritical = false
            };

            for (int i = 0; i < hitCount; i++)
            {
                Collider2D hit = _hitResult[i];
                IDamageable damageable = hit.GetComponentInParent<IDamageable>();
                if (damageable == null || ReferenceEquals(damageable, Owner))
                    continue;

                if (!hitTargets.Add(damageable))
                    continue;

                damageable.ApplyDamage(damageData, hit.ClosestPoint(center), _direction, -_direction);
                didHit = true;
            }

            return didHit;
        }
    }
}
