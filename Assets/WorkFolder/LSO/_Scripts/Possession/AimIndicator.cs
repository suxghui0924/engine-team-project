using System.Collections.Generic;
using UnityEngine;
using WorkFolder.LSO._Scripts.Enemy;
using WorkFolder.LSO._Scripts.Enemy.Interfaces;
using WorkFolder.SUH._Scripts.Possession;
using EnemyBase = WorkFolder.LSO._Scripts.Enemy.Enemy;

namespace WorkFolder.LSO._Scripts.Possession
{
    public sealed class AimIndicator : MonoBehaviour
    {
        private const float WallGap = .01f;
        private const int MaxPoints = 3;

        [SerializeField] private PossessionAim aim;
        [SerializeField] private PossessionController controller;
        [SerializeField] private LineRenderer moveLine;
        [SerializeField] private LineRenderer hitLine;
        [SerializeField] private Transform reticle;
        [SerializeField] private Transform hitMark;
        [SerializeField] private LayerMask wallMask = 1 << 6;

        private readonly List<RaycastHit2D> _casts = new();
        private readonly Vector3[] _points = new Vector3[MaxPoints];
        private ContactFilter2D _filter;
        private GameObject _hostObject;
        private EnemyBase _hostEnemy;
        private Collider2D _hostCollider;
        private Transform _target;

        private void Awake()
        {
            _filter.useTriggers = true;
            _filter.SetLayerMask(controller.EnemyMask | wallMask);
            moveLine.positionCount = 2;
        }

        private void LateUpdate()
        {
            IPossessable target = aim.Target;
            bool visible = target != null;
            moveLine.enabled = visible;
            reticle.gameObject.SetActive(visible);
            hitLine.enabled = false;
            hitMark.gameObject.SetActive(false);
            if (!visible)
                return;

            Vector2 end = target.GameObject.transform.position;
            moveLine.SetPosition(0, controller.BodyPosition);
            moveLine.SetPosition(1, end);
            reticle.position = end;

            if (controller.Host is IPossessionTarget host)
                DrawHit(host.GameObject, target.GameObject.transform);
        }

        private void DrawHit(GameObject host, Transform target)
        {
            CacheHost(host);
            _target = target;

            Bounds bounds = _hostCollider.bounds;
            Vector2 origin = bounds.center;
            Vector2 direction = (origin - (Vector2)target.position).normalized;
            float remain = _hostEnemy.Rule.launchSpeed * _hostEnemy.Rule.launchTime;
            int count = 1;
            _points[0] = origin;

            for (int bounce = 0; bounce < MaxPoints - 1; bounce++)
            {
                if (!TryCast(origin, bounds.size, direction, remain, out RaycastHit2D hit))
                {
                    _points[count++] = origin + direction * remain;
                    break;
                }

                _points[count++] = hit.centroid;
                if (!IsWall(hit.collider))
                {
                    hitMark.position = hit.collider.GetComponentInParent<EnemyBase>().transform.position;
                    hitMark.gameObject.SetActive(true);
                    break;
                }

                if (bounce > 0 || !hit.collider.TryGetComponent<BounceWall>(out _))
                    break;

                remain -= hit.distance;
                direction = Vector2.Reflect(direction, hit.normal);
                origin = hit.centroid + hit.normal * WallGap;
            }

            hitLine.positionCount = count;
            for (int i = 0; i < count; i++)
                hitLine.SetPosition(i, _points[i]);
            hitLine.enabled = true;
        }

        private void CacheHost(GameObject host)
        {
            if (host == _hostObject)
                return;

            _hostObject = host;
            _hostEnemy = host.GetComponent<EnemyBase>();
            _hostCollider = host.GetComponent<Collider2D>();
        }

        private bool TryCast(Vector2 origin, Vector2 size, Vector2 direction, float distance, out RaycastHit2D nearest)
        {
            nearest = default;
            float best = float.PositiveInfinity;
            Physics2D.BoxCast(origin, size, 0f, direction, _filter, _casts, distance);

            foreach (RaycastHit2D hit in _casts)
            {
                Transform other = hit.collider.transform;
                if (hit.distance >= best || other.IsChildOf(_hostObject.transform) || other.IsChildOf(_target))
                    continue;

                if (!IsWall(hit.collider) && hit.collider.GetComponentInParent<EnemyBase>() == null)
                    continue;

                best = hit.distance;
                nearest = hit;
            }

            return best < float.PositiveInfinity;
        }

        private bool IsWall(Collider2D other) =>
            !other.isTrigger && (wallMask.value & (1 << other.gameObject.layer)) != 0;
    }
}
