using System.Collections.Generic;
using SkillSystem;
using UnityEngine;
using WorkFolder.LSO._Scripts.Enemy.Data;
using EnemyBase = WorkFolder.LSO._Scripts.Enemy.Enemy;

namespace WorkFolder.LSO._Scripts.Enemy.Skills
{
    public sealed class EnemyProjectileSkill : AbstractSkill
    {
        [SerializeField] private SkillUse use;
        [SerializeField] private EnemyProjectile prefab;
        [SerializeField] private int poolSize = 3;
        [SerializeField] private float speed = 6f;
        [SerializeField] private float range = 6f;
        [SerializeField] private bool aimAtTarget;
        [SerializeField] private bool bothSides;
        [SerializeField] private Vector2 spawnOffset;
        [SerializeField] private float holdTime = 0.3f;

        private readonly List<EnemyProjectile> _projectiles = new();
        private EnemyBase _enemy;
        private float _timer;

        private void OnDestroy()
        {
            _enemy.Respawned -= HandleRespawned;
            foreach (EnemyProjectile projectile in _projectiles)
                if (projectile)
                    Destroy(projectile.gameObject);
        }

        public override void InitializeSkill(ISkillModule skillModule)
        {
            base.InitializeSkill(skillModule);
            _enemy = GetComponentInParent<EnemyBase>();
            for (int i = 0; i < poolSize; i++)
                CreateProjectile();

            _enemy.Respawned += HandleRespawned;
        }

        public override bool CanUseSkill(GameObject target = null)
        {
            if (!_enemy.Allows(use))
                return false;

            if (NormalizedCoolTime > 0f)
                return false;

            if (target == null || target == _enemy.gameObject)
                return true;

            Vector2 offset = (Vector2)target.transform.position - (Vector2)_enemy.transform.position;
            float range = SkillData.maxRange * SkillData.maxRange;
            return offset.sqrMagnitude <= range;
        }

        public override void UseSkill(GameObject target = null)
        {
            base.UseSkill(target);
            float facing = Mathf.Sign(_enemy.Renderer.FacingDirection.x);
            Vector2 position = (Vector2)_enemy.transform.position + new Vector2(spawnOffset.x * facing, spawnOffset.y);
            Vector2 direction = aimAtTarget && target != null && target != _enemy.gameObject
                ? ((Vector2)target.transform.position - position).normalized
                : new Vector2(facing, 0f);

            _enemy.Renderer.SetMovementDirection(direction);
            _enemy.Renderer.RenderClip(SkillData.defaultAnimation.HashValue);
            float damage = _skillModule.GetBaseDamage(SkillData) * SkillData.damageMultiplier;
            GetProjectile().Launch(position, direction, speed, range, damage, _enemy.HitFilter, _enemy);
            if (bothSides)
                GetProjectile().Launch(position, -direction, speed, range, damage, _enemy.HitFilter, _enemy);

            _timer = holdTime;
        }

        public override void OnUpdateSkill()
        {
            _timer -= Time.deltaTime;
            if (_timer <= 0f)
                CleanUpSkillData();
        }

        private EnemyProjectile GetProjectile()
        {
            foreach (EnemyProjectile projectile in _projectiles)
                if (!projectile.gameObject.activeSelf)
                    return projectile;

            return CreateProjectile();
        }

        private EnemyProjectile CreateProjectile()
        {
            EnemyProjectile projectile = Instantiate(prefab);
            projectile.gameObject.SetActive(false);
            _projectiles.Add(projectile);
            return projectile;
        }

        private void HandleRespawned()
        {
            foreach (EnemyProjectile projectile in _projectiles)
                projectile.gameObject.SetActive(false);
        }
    }
}
