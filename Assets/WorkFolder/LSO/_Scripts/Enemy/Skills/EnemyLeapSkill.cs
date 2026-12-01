using System.Collections.Generic;
using SkillSystem;
using UnityEngine;
using WorkFolder.LSO._Scripts.Enemy.Data;
using EnemyBase = WorkFolder.LSO._Scripts.Enemy.Enemy;

namespace WorkFolder.LSO._Scripts.Enemy.Skills
{
    public sealed class EnemyLeapSkill : AbstractSkill
    {
        [SerializeField] private float reach = 6f;
        [SerializeField] private float footGap = 1f;
        [SerializeField] private float telegraphTime = .35f;
        [SerializeField] private float recoverTime = .85f;
        [SerializeField] private LayerMask groundMask = 1 << 6;

        private readonly List<RaycastHit2D> _groundHits = new();
        private EnemyBase _enemy;
        private Rigidbody2D _body;
        private Collider2D _collider;
        private ContactFilter2D _filter;
        private float _direction;
        private bool _prepared;
        private bool _airborne;

        public float TelegraphTime => telegraphTime;
        public float RecoverTime => recoverTime;

        public override void InitializeSkill(ISkillModule skillModule)
        {
            base.InitializeSkill(skillModule);
            _enemy = GetComponentInParent<EnemyBase>();
            _body = _enemy.GetComponent<Rigidbody2D>();
            _collider = _enemy.GetComponent<Collider2D>();
            _filter.SetLayerMask(groundMask);
            _filter.useTriggers = false;
        }

        public override bool CanUseSkill(GameObject target = null)
        {
            if (_enemy.IsPossessed || NormalizedCoolTime > 0f)
                return false;

            if (_prepared)
                return true;

            if (!_enemy.Sensor.HasTarget)
                return false;

            Bounds feet = _enemy.Sensor.Target.GetComponent<Collider2D>().bounds;
            Bounds body = _collider.bounds;
            float offset = feet.center.x - body.center.x;
            return offset * _enemy.Renderer.FacingDirection.x >= 0f &&
                   Mathf.Abs(offset) <= reach && Mathf.Abs(feet.min.y - body.min.y) <= footGap;
        }

        public void Prepare()
        {
            _direction = Mathf.Sign(_enemy.Sensor.Target.position.x - _enemy.transform.position.x);
            _enemy.Renderer.SetMovementDirection(new Vector2(_direction, 0f));
            _prepared = true;
        }

        public void CancelPrepare() => _prepared = false;

        public override void UseSkill(GameObject target = null)
        {
            base.UseSkill(target);
            _prepared = false;
            _airborne = false;
            _body.linearVelocity = new Vector2(_direction * _enemy.Data.moveSpeed, _enemy.Data.jumpPower);
            _enemy.Renderer.RenderClip(SkillData.defaultAnimation.HashValue);
        }

        public override void OnUpdateSkill()
        {
            bool grounded = IsGrounded();
            if (_body.linearVelocity.y > 0f || !grounded)
                _airborne = true;

            if (_airborne && grounded && _body.linearVelocity.y <= 0f)
                CleanUpSkillData();
        }

        public override void CleanUpSkillData()
        {
            _prepared = false;
            if (!_enemy.IsPossessed)
                _enemy.Mover.StopImplement();
            base.CleanUpSkillData();
        }

        private bool IsGrounded()
        {
            _collider.Cast(Vector2.down, _filter, _groundHits, .05f);
            foreach (RaycastHit2D hit in _groundHits)
                if (hit.rigidbody != _body && hit.normal.y > .5f)
                    return true;

            return false;
        }
    }
}
