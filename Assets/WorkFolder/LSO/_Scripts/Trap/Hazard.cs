

using System;
using System.Collections.Generic;
using CombatSystem;
using DevLib.ModuleSystem;
using UnityEngine;
using WorkFolder.LSO._Scripts.Enemy.Interfaces;
using EnemyBase = WorkFolder.LSO._Scripts.Enemy.Enemy;

namespace WorkFolder.LSO._Scripts.Trap
{
    public sealed class Hazard : MonoBehaviour
    {
        [SerializeField] private HazardSO data;

        private readonly Dictionary<IDamageable, float> _nextHits = new();

        public event Action<IDamageable> OnContact;

        private void OnDisable() => _nextHits.Clear();

        private void OnTriggerEnter2D(Collider2D other) => HitTarget(other);

        private void OnTriggerStay2D(Collider2D other) => HitTarget(other);

        private void HitTarget(Collider2D other)
        {
            IDamageable damageable = other.GetComponentInParent<IDamageable>();
            
            //예외 처리
            if (damageable == null)
                return;

            if (damageable is EnemyBase { HazardImmune: true })
                return;
            
            //연타 방지
            if (_nextHits.TryGetValue(damageable, out float nextHit) && Time.time < nextHit)
                return;

            _nextHits[damageable] = Time.time + data.cooldown;
            Vector2 origin = transform.position;
            Vector2 direction = ((Vector2)other.bounds.center - origin).normalized;
            DamageData damageData = new()
            {
                DamageAmount = data.damage,
                DirectedKBForce = Vector2.zero,
                IsCritical = false
            };

            damageable.ApplyDamage(damageData, other.ClosestPoint(origin), direction, -direction);

            TrapResolver resolver = FindResolver(other);
            if (resolver != null)
                resolver.ResolveHazard();

            OnContact?.Invoke(damageable);
        }

        private TrapResolver FindResolver(Collider2D other)
        {
            ModuleOwner owner = other.GetComponentInParent<ModuleOwner>();
            if (owner == null)
                return null;

            TrapResolver resolver = owner.GetModule<TrapResolver>();
            if (resolver != null)
                return resolver;

            IPossessionTarget possession = owner.GetModule<IPossessionTarget>();
            if (possession == null || !possession.IsPossessed)
                return null;

            return possession.Player.GetModule<TrapResolver>();
        }
    }
}
