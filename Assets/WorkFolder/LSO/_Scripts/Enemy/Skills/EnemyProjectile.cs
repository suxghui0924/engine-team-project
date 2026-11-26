using System.Collections.Generic;
using CombatSystem;
using DevLib.ModuleSystem;
using UnityEngine;
using WorkFolder.LSO._Scripts.Enemy.Data;
using EnemyBase = WorkFolder.LSO._Scripts.Enemy.Enemy;

namespace WorkFolder.LSO._Scripts.Enemy.Skills
{
    public sealed class EnemyProjectile : MonoBehaviour
    {
        [SerializeField] private Vector2 size = new(0.5f, 0.5f);
        [SerializeField] private bool pierce;
        [SerializeField] private LayerMask wallMask = 1 << 6;

        private readonly List<Collider2D> _hits = new();
        private readonly HashSet<IDamageable> _hitTargets = new();
        private Vector2 _position;
        private Vector2 _direction;
        private float _speed;
        private float _range;
        private float _travelled;
        private ContactFilter2D _filter;
        private ContactFilter2D _bodyFilter;
        private DamageData _damageData;

        private void FixedUpdate()
        {
            float step = _speed * Time.fixedDeltaTime;
            _position += _direction * step;
            transform.position = _position;
            _travelled += step;

            if (Physics2D.OverlapBox(_position, size, 0f, wallMask))
            {
                gameObject.SetActive(false);
                return;
            }

            Physics2D.OverlapBox(_position, size, 0f, _bodyFilter, _hits);
            foreach (Collider2D hit in _hits)
            {
                if (hit.GetComponentInParent<EnemyBase>() is not EnemyBase body ||
                    body.State != EnemyStateType.Launched)
                    continue;

                gameObject.SetActive(false);
                return;
            }

            Physics2D.OverlapBox(_position, size, 0f, _filter, _hits);
            foreach (Collider2D hit in _hits)
            {
                if (hit.GetComponentInParent<IDamageable>() is not IDamageable damageable ||
                    ReferenceEquals(damageable, _damageData.Dealer))
                    continue;

                if (!_hitTargets.Add(damageable))
                    continue;

                damageable.ApplyDamage(_damageData, hit.ClosestPoint(_position), _direction, -_direction);
                if (pierce)
                    continue;

                gameObject.SetActive(false);
                return;
            }

            if (_travelled >= _range)
                gameObject.SetActive(false);
        }

        public void Launch(Vector2 position, Vector2 direction, float speed, float range, float damage,
            ContactFilter2D filter, ModuleOwner dealer)
        {
            _position = position;
            _direction = direction;
            _speed = speed;
            _range = range;
            _filter = filter;
            _bodyFilter.useTriggers = true;
            _bodyFilter.useLayerMask = false;
            _damageData = new()
            {
                Dealer = dealer,
                DamageAmount = damage,
                DirectedKBForce = Vector2.zero,
                IsCritical = false
            };
            transform.position = position;
            transform.right = direction;
            _travelled = 0f;
            _hitTargets.Clear();
            gameObject.SetActive(true);
        }
    }
}
