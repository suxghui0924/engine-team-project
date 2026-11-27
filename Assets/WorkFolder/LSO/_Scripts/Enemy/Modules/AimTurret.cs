using System.Collections.Generic;
using DevLib.ModuleSystem;
using UnityEngine;
using WorkFolder.LSO._Scripts.Enemy.Data;
using WorkFolder.LSO._Scripts.Enemy.Skills;
using WorkFolder.SUH._Scripts.Possession;
using EnemyBase = WorkFolder.LSO._Scripts.Enemy.Enemy;

namespace WorkFolder.LSO._Scripts.Enemy.Modules
{
    public sealed class AimTurret : MonoModule, IAfterInitModule
    {
        [SerializeField] private PossessionController controller;
        [SerializeField] private EnemyProjectile prefab;
        [SerializeField] private Transform muzzle;
        [SerializeField] private LineRenderer aimLine;
        [SerializeField] private Color trackingColor = Color.white;
        [SerializeField] private Color lockedColor = Color.red;
        [SerializeField] private float aimRange = 13.75f;
        [SerializeField] private float firstDelay = .9f;
        [SerializeField] private float fireInterval = 1.5f;
        [SerializeField] private float resumeDelay = .5f;
        [SerializeField] private float lockTime = .35f;
        [SerializeField] private float speed = 11.875f;
        [SerializeField] private float lifeTime = 2.4f;
        [SerializeField] private float damage = 1f;

        private readonly List<EnemyProjectile> _projectiles = new();
        private EnemyBase _enemy;
        private Vector2 _aimPoint;
        private float _timer;
        private bool _locked;

        private void Update()
        {
            if (_enemy.IsPossessed || _enemy.IsEmpty || _enemy.IsTransported ||
                _enemy.State == EnemyStateType.Launched)
            {
                aimLine.enabled = false;
                return;
            }

            Vector2 target = controller.BodyPosition;
            if ((target - (Vector2)_enemy.transform.position).sqrMagnitude > aimRange * aimRange)
            {
                _timer = Mathf.Max(_timer, resumeDelay);
                _locked = false;
                aimLine.enabled = false;
                return;
            }

            _timer -= Time.deltaTime;
            if (!_locked)
            {
                _aimPoint = target;
                _locked = _timer < lockTime;
            }

            aimLine.enabled = true;
            Color color = _locked ? lockedColor : trackingColor;
            aimLine.startColor = color;
            aimLine.endColor = color;
            aimLine.SetPosition(0, muzzle.position);
            aimLine.SetPosition(1, _aimPoint);
            if (_timer > 0f)
                return;

            Vector2 origin = muzzle.position;
            GetProjectile().Launch(origin, (_aimPoint - origin).normalized, speed, speed * lifeTime,
                damage, _enemy.HitFilter, _enemy);
            _timer = fireInterval;
            _locked = false;
        }

        private void OnDisable()
        {
            aimLine.enabled = false;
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
            _enemy.Respawned += HandleRespawned;
            aimLine.useWorldSpace = true;
            aimLine.positionCount = 2;
            aimLine.enabled = false;
            _timer = firstDelay;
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
            _timer = firstDelay;
            _locked = false;
            aimLine.enabled = false;
            foreach (EnemyProjectile projectile in _projectiles)
                projectile.gameObject.SetActive(false);
        }
    }
}
