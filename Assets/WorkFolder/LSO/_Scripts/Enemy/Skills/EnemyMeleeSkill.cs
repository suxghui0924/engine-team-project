using DevLib.HashDataSystem;
using SkillSystem;
using UnityEngine;
using WorkFolder.LSO._Scripts.Enemy.Data;
using EnemyBase = WorkFolder.LSO._Scripts.Enemy.Enemy;

namespace WorkFolder.LSO._Scripts.Enemy.Skills
{
    public sealed class EnemyMeleeSkill : AbstractSkill
    {
        [SerializeField] private EnemyDamageCaster caster;
        [SerializeField] private HashDataSO possessedAnimation;
        [SerializeField] private SkillUse use;
        [SerializeField] private float heavyScale = 1.5f;

        private EnemyBase _enemy;
        private Vector2 _direction;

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

            if (target == null)
                return false;

            Vector2 offset = (Vector2)target.transform.position - (Vector2)_enemy.transform.position;
            float range = SkillData.maxRange * SkillData.maxRange;
            if (offset.sqrMagnitude > range)
                return false;

            return true;
        }

        public override void UseSkill(GameObject target = null)
        {
            base.UseSkill(target);
            Vector2 offset = (Vector2)target.transform.position - (Vector2)_enemy.transform.position;
            _direction = offset.sqrMagnitude < 0.0001f ? _enemy.Renderer.FacingDirection : offset.normalized;
            _enemy.Renderer.SetMovementDirection(_direction);
            _enemy.Renderer.OnDamageCast += HandleDamageCast;
            _enemy.Renderer.OnHeavyCast += HandleHeavyCast;
            _enemy.Renderer.OnAnimationEnd += HandleAnimationEnd;

            HashDataSO clip = _enemy.IsPossessed ? possessedAnimation : SkillData.defaultAnimation;
            _enemy.Renderer.RenderClip(clip.HashValue);
        }

        public override void CleanUpSkillData()
        {
            _enemy.Renderer.OnDamageCast -= HandleDamageCast;
            _enemy.Renderer.OnHeavyCast -= HandleHeavyCast;
            _enemy.Renderer.OnAnimationEnd -= HandleAnimationEnd;
            base.CleanUpSkillData();
        }

        private void HandleDamageCast()
        {
            float damage = _skillModule.GetBaseDamage(SkillData) * SkillData.damageMultiplier;
            caster.CastDamage(damage, _direction, SkillData.kbForce);
        }

        private void HandleAnimationEnd() => CleanUpSkillData();

        private void HandleHeavyCast()
        {
            float damage = _skillModule.GetBaseDamage(SkillData) * SkillData.damageMultiplier;
            caster.CastDamage(damage, _direction, SkillData.kbForce, heavyScale);
        }
    }
}
