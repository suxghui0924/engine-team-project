using System.Collections.Generic;
using CombatSystem;
using DevLib.ModuleSystem;
using UnityEngine;
using EnemyBase = WorkFolder.LSO._Scripts.Enemy.Enemy;

namespace WorkFolder.LSO._Scripts.Enemy.Modules
{
    public sealed class EnemyContactDamage : MonoModule, IAfterInitModule
    {
        [SerializeField] private Collider2D body;

        private readonly List<Collider2D> _hits = new();
        private readonly Dictionary<IDamageable, float> _nextHits = new();
        private EnemyBase _enemy;

        private void FixedUpdate()
        {
            if (_enemy.IsPossessed || _enemy.Data.contactDamage <= 0f)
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
                IDamageable damageable = hit.GetComponentInParent<IDamageable>();
                if (ReferenceEquals(damageable, _enemy))
                    continue;

                if (_nextHits.TryGetValue(damageable, out float nextHit) && Time.time < nextHit)
                    continue;

                _nextHits[damageable] = Time.time + _enemy.Rule.contactInterval;
                Vector2 direction = ((Vector2)hit.bounds.center - origin).normalized;
                damageable.ApplyDamage(damageData, hit.ClosestPoint(origin), direction, -direction);
            }
        }

        private void OnDestroy() => _enemy.Respawned -= HandleRespawned;

        public void AfterInit()
        {
            _enemy = (EnemyBase)Owner;
            _enemy.Respawned += HandleRespawned;
        }

        private void HandleRespawned() => _nextHits.Clear();
    }
}
