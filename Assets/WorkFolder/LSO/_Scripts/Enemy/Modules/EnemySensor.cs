using System.Collections.Generic;
using DevLib.ModuleSystem;
using UnityEngine;
using WorkFolder.LSO._Scripts.Enemy.Interfaces;
using EnemyBase = WorkFolder.LSO._Scripts.Enemy.Enemy;

namespace WorkFolder.LSO._Scripts.Enemy.Modules
{
    public sealed class EnemySensor : MonoModule, IEnemySensor, IAfterInitModule
    {
        [SerializeField] private LayerMask playerMask;
        [SerializeField] private LayerMask groundMask = 1 << 6;
        
        private readonly List<Collider2D> _hits = new();
        private EnemyBase _enemy;
        private Collider2D _body;
        private ContactFilter2D _filter;
        private float _loseTimer;
        
        public bool HasTarget { get; private set; }
        public Transform Target { get; private set; }

        public void AfterInit()
        {
            _enemy = (EnemyBase)Owner;
            _body = _enemy.GetComponent<Collider2D>();
            _filter.SetLayerMask(playerMask);
            _filter.useTriggers = true;
        }
        
        // 업데이트에서 호출해주어서 계속 호출됨
        public void Tick(float dt)
        {
            //이 오브젝트의 트랜스폼을 사용
            Vector2 origin = transform.position;
            if (_enemy.Data.boxDetection)
                Physics2D.OverlapBox(origin, new Vector2(_enemy.Data.sightRange * 2f,
                    (_enemy.Data.sightHeight + _body.bounds.size.y) * 2f), 0f, _filter, _hits);
            else
                Physics2D.OverlapCircle(origin, _enemy.Data.sightRange, _filter, _hits);
            
            //간단하게 엄청 큰 수
            float closest = float.PositiveInfinity;
            
            float range = _enemy.Data.sightRange * _enemy.Data.sightRange;
            float halfAngle = _enemy.Data.sightAngle * 0.5f;
            Vector2 facing = _enemy.Renderer.FacingDirection;
            bool detected = false;

            foreach (Collider2D hit in _hits)
            {
                Vector2 offset = (Vector2)hit.transform.position - origin;
                if (_enemy.Data.boxDetection)
                {
                    Bounds target = hit.attachedRigidbody.GetComponent<Collider2D>().bounds;
                    offset = target.center - _body.bounds.center;
                    if (Mathf.Abs(offset.x) >= _enemy.Data.sightRange ||
                        Mathf.Abs(target.min.y - _body.bounds.min.y) >= _enemy.Data.sightHeight ||
                        offset.sqrMagnitude > closest)
                        continue;

                    closest = offset.sqrMagnitude;
                    Target = hit.attachedRigidbody.transform;
                    detected = true;
                    continue;
                }
                
                if (Mathf.Abs(offset.y) > _enemy.Data.sightHeight ||
                    Vector2.Angle(facing, offset) > halfAngle ||
                    offset.sqrMagnitude > range || offset.sqrMagnitude > closest)
                    continue;

                closest = offset.sqrMagnitude;
                Target = hit.transform;
                detected = true;
            }
            
            //감지 되었다면
            if (detected)
            {
                HasTarget = true;
                _loseTimer = _enemy.Rule.chaseKeepTime;
                return;
            }
            
            // 0 아래로 안내려가게 하기
            _loseTimer = Mathf.Max(0f, _loseTimer - dt);
            HasTarget = HasTarget && _loseTimer > 0f;
            if (!HasTarget)
                Target = null;
        }

        public bool HasGroundAhead(float direction)
        {
            if (Mathf.Abs(direction) < 0.01f)
                return true;

            Vector2 origin = (Vector2)_enemy.transform.position +
                             Vector2.right * (Mathf.Sign(direction) * _enemy.Data.edgeCheckX);
            return Physics2D.Raycast(origin, Vector2.down, _enemy.Data.edgeCheckDown, groundMask);
        }

        public void ClearTarget()
        {
            HasTarget = false;
            Target = null;
            _loseTimer = 0f;
        }

        public bool HasWallAhead(float direction)
        {
            if (Mathf.Abs(direction) < 0.01f)
                return false;

            return Physics2D.Raycast(_body.bounds.center, Vector2.right * Mathf.Sign(direction),
                _enemy.Data.edgeCheckX, groundMask);
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (!isActiveAndEnabled)
                return;

            EnemyBase enemy = GetComponentInParent<EnemyBase>();
            Vector2 origin = transform.position;
            float range = enemy.Data.sightRange;
            float halfAngle = enemy.Data.sightAngle * 0.5f;
            Vector2 facing = GetComponentInParent<IEnemyRenderer>().FacingDirection;

            Gizmos.color = HasTarget ? Color.red : Color.yellow;
            Gizmos.DrawWireSphere(origin, range);

            float height = enemy.Data.sightHeight;
            Gizmos.DrawLine(origin + Vector2.left * range + Vector2.up * height,
                origin + Vector2.right * range + Vector2.up * height);
            Gizmos.DrawLine(origin + Vector2.left * range + Vector2.down * height,
                origin + Vector2.right * range + Vector2.down * height);

            Vector2 left = Quaternion.Euler(0f, 0f, halfAngle) * facing;
            Vector2 right = Quaternion.Euler(0f, 0f, -halfAngle) * facing;
            Gizmos.DrawLine(origin, origin + left * range);
            Gizmos.DrawLine(origin, origin + right * range);
            Gizmos.DrawLine(origin, origin + facing * range);

            Vector2 foot = enemy.transform.position;
            float depth = enemy.Data.edgeCheckDown;
            Gizmos.color = Color.cyan;
            foreach (float side in new[] { -1f, 1f })
            {
                Vector2 probe = foot + Vector2.right * (side * enemy.Data.edgeCheckX);
                Gizmos.DrawLine(probe, probe + Vector2.down * depth);
            }

            if (!HasTarget)
                return;

            Gizmos.color = Color.red;
            Gizmos.DrawLine(origin, Target.position);
        }
#endif
    }
}
