using SkillSystem;
using UnityEngine;
using WorkFolder.LSO._Scripts.Enemy.Data;
using EnemyBase = WorkFolder.LSO._Scripts.Enemy.Enemy;

namespace WorkFolder.LSO._Scripts.Enemy.Skills
{
    public sealed class EnemyHitboxSkill : AbstractSkill
    {
        [SerializeField] private SkillUse use;
        [SerializeField] private float activeTime = 0.3f;
        [SerializeField] private EnemyDamageCaster caster;

        private EnemyBase _enemy;
        private Vector2 _direction;
        private float _timer;

        public override void InitializeSkill(ISkillModule skillModule)
        {
            base.InitializeSkill(skillModule);
            _enemy = GetComponentInParent<EnemyBase>();
            caster.InitCaster(_enemy);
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
            _direction = target != null && target != _enemy.gameObject
                ? ((Vector2)target.transform.position - (Vector2)_enemy.transform.position).normalized
                : _enemy.Renderer.FacingDirection;

            _enemy.Renderer.RenderClip(SkillData.defaultAnimation.HashValue);
            caster.BeginSweep();
            _timer = activeTime;
        }

        public override void OnUpdateSkill()
        {
            float damage = _skillModule.GetBaseDamage(SkillData) * SkillData.damageMultiplier;
            caster.Sweep(damage, _direction, SkillData.kbForce);
            _timer -= Time.deltaTime;
            if (_timer <= 0f)
                CleanUpSkillData();
        }
    }
}
