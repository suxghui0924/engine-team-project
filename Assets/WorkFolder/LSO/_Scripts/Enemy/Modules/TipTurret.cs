using System.Collections.Generic;
using DevLib.ModuleSystem;
using UnityEngine;
using WorkFolder.LSO._Scripts.Enemy.Data;
using WorkFolder.LSO._Scripts.Enemy.Interfaces;
using WorkFolder.LSO._Scripts.Enemy.Skills;
using EnemyBase = WorkFolder.LSO._Scripts.Enemy.Enemy;

namespace WorkFolder.LSO._Scripts.Enemy.Modules
{
    public sealed class TipTurret : MonoModule, IAfterInitModule, ILaunchReceiver
    {
        [SerializeField] private EnemyProjectile prefab;
        [SerializeField] private Transform muzzle;
        [SerializeField] private float tipAngle = 45f;
        [SerializeField] private float fireInterval = .3f;
        [SerializeField] private int shotCount = 3;
        [SerializeField] private float speed = 11.875f;
        [SerializeField] private float lifeTime = 2.4f;
        [SerializeField] private float damage = 1f;

        private readonly List<EnemyProjectile> _projectiles = new();
        private EnemyBase _enemy;
        private Quaternion _rotation;
        private ContactFilter2D _filter;
        private float _timer;
        private int _shots;

        private void Update()
        {
            if (_shots <= 0 || _enemy.IsPossessed || _enemy.IsTransported ||
                _enemy.State == EnemyStateType.Launched)
                return;

            _timer -= Time.deltaTime;
            if (_timer > 0f)
                return;

            GetProjectile().Launch(muzzle.position, muzzle.up, speed, speed * lifeTime,
                damage, _filter, _enemy);
            _shots--;
            _timer += fireInterval;
        }

        private void OnDisable()
        {
            _shots = 0;
            foreach (EnemyProjectile projectile in _projectiles)
                projectile.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            _enemy.Respawned -= HandleRespawned;
            foreach (EnemyProjectile projectile in _projectiles)
                if (projectile)
                    Destroy(projectile.gameObject);
        }

        public void AfterInit()
        {
            _enemy = (EnemyBase)Owner;
            _rotation = transform.localRotation;
            _filter.SetLayerMask(_enemy.Rule.playerMask | _enemy.Rule.enemyMask);
            _filter.useTriggers = true;
            _enemy.Respawned += HandleRespawned;
        }

        public bool Receive(EnemyBase from, Vector2 velocity)
        {
            if (_enemy.State == EnemyStateType.Launched)
                return false;

            transform.localRotation = _rotation * Quaternion.Euler(0f, 0f, -Mathf.Sign(velocity.x) * tipAngle);
            _shots = shotCount;
            _timer = fireInterval;
            return false;
        }

        private EnemyProjectile GetProjectile()
        {
            foreach (EnemyProjectile projectile in _projectiles)
                if (!projectile.gameObject.activeSelf)
                    return projectile;

            EnemyProjectile shot = Instantiate(prefab);
            shot.gameObject.SetActive(false);
            _projectiles.Add(shot);
            return shot;
        }

        private void HandleRespawned()
        {
            _shots = 0;
            transform.localRotation = _rotation;
            foreach (EnemyProjectile projectile in _projectiles)
                projectile.gameObject.SetActive(false);
        }
    }
}
