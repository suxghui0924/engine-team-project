using SkillSystem;
using UnityEngine;
using WorkFolder.LSO._Scripts.Enemy.Data;
using EnemyBase = WorkFolder.LSO._Scripts.Enemy.Enemy;

namespace WorkFolder.LSO._Scripts.Enemy.Skills
{
    public sealed class EnemyChargeSkill : AbstractSkill
    {
        [SerializeField] private SkillUse use;
        [SerializeField] private ChargeAim aim;
        [SerializeField] private float speed = 8f;
        [SerializeField] private float distance = 5f;
        [SerializeField] private float diveAngle = 45f;
        [SerializeField] private bool stopAtLedge = true;
        [SerializeField] private bool stunOnWall;
        [SerializeField] private bool killOnEnd;
        [SerializeField] private EnemyDamageCaster caster;
        [SerializeField] private LayerMask wallMask = 1 << 6;
        [SerializeField] private float wallCheck = 0.6f;

        private EnemyBase _enemy;
        private Rigidbody2D _body;
        private Collider2D _collider;
        private Vector2 _direction;
        private float _travelled;

        public override void InitializeSkill(ISkillModule skillModule)
        {
            base.InitializeSkill(skillModule);
            _enemy = GetComponentInParent<EnemyBase>();
            caster.InitCaster(_enemy);
            _body = _enemy.GetComponent<Rigidbody2D>();
            _collider = _enemy.GetComponent<Collider2D>();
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
            _direction = new Vector2(facing, 0f);
            if (aim == ChargeAim.Target && target != null && target != _enemy.gameObject)
                _direction = ((Vector2)target.transform.position - (Vector2)_enemy.transform.position).normalized;
            else if (aim == ChargeAim.Dive)
            {
                float angle = diveAngle * Mathf.Deg2Rad;
                _direction = new Vector2(facing * Mathf.Cos(angle), -Mathf.Sin(angle));
            }

            _enemy.Renderer.SetMovementDirection(_direction);
            _enemy.Renderer.RenderClip(SkillData.defaultAnimation.HashValue);
            caster.BeginSweep();
            _travelled = 0f;
        }

        public override void OnUpdateSkill()
        {
            RaycastHit2D hit = Physics2D.Raycast(_collider.bounds.center, _direction, wallCheck, wallMask);
            if (hit)
            {
                if (stunOnWall)
                    _enemy.ApplyHitStun();

                Finish();
                return;
            }

            if (stopAtLedge && _body.gravityScale > 0f && !_enemy.Sensor.HasGroundAhead(_direction.x))
            {
                Finish();
                return;
            }

            _body.linearVelocity = _body.gravityScale > 0f
                ? new Vector2(_direction.x * speed, _body.linearVelocity.y)
                : _direction * speed;

            float damage = _skillModule.GetBaseDamage(SkillData) * SkillData.damageMultiplier;
            caster.Sweep(damage, _direction, SkillData.kbForce);
            _travelled += speed * Time.deltaTime;
            if (_travelled >= distance)
                Finish();
        }

        public override void CleanUpSkillData()
        {
            _enemy.Mover.StopImplement();
            base.CleanUpSkillData();
        }

        private void Finish()
        {
            CleanUpSkillData();
            if (killOnEnd && _enemy.IsPossessed)
                _enemy.Kill();
        }
    }
}
