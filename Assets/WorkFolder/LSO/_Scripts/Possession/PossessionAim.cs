using System.Collections.Generic;
using DevLib.InputSO;
using UnityEngine;
using WorkFolder.LSO._Scripts.Enemy.Interfaces;
using WorkFolder.SUH._Scripts.Possession;
using EnemyBase = WorkFolder.LSO._Scripts.Enemy.Enemy;

namespace WorkFolder.LSO._Scripts.Possession
{
    public sealed class PossessionAim : MonoBehaviour
    {
        [SerializeField] private PossessionController controller;
        [SerializeField] private InputSO input;
        [SerializeField] private LayerMask wallMask = 1 << 6;
        [SerializeField, Min(.1f)] private float range = 9.375f;
        [SerializeField, Range(0f, 1f)] private float deadZone = .3f;
        [SerializeField, Min(0f)] private float snapRadius = 1.5f;
        private readonly List<Collider2D> _hits = new();
        private ContactFilter2D _filter;
        private Camera _camera;
        private bool _stick;

        public IPossessable Target { get; private set; }
        public Vector2 Point { get; private set; }
        public float Range => controller.Host is IPossessionTarget host
            ? host.GameObject.GetComponent<EnemyBase>().Data.aimRange : range;

        private void Awake()
        {
            _camera = Camera.main;
            _filter.useTriggers = true;
        }

        private void Update()
        {
            Target = null;
            if (!controller.IsReady)
                return;

            Vector2 origin = controller.BodyPosition;
            Point = GetPoint(origin);
            Physics2D.OverlapCircle(origin, Range, _filter, _hits);

            float best = float.PositiveInfinity;
            foreach (Collider2D hit in _hits)
            {
                IPossessable target = hit.GetComponentInParent<IPossessable>();
                if (!CanAim(target, origin))
                    continue;

                float distance = GetGap(target.GameObject.transform.position, origin);
                if (distance >= best)
                    continue;

                best = distance;
                Target = target;
            }
        }

        private Vector2 GetPoint(Vector2 origin)
        {
            Vector2 stick = input.AimInput;
            _stick = stick.magnitude > deadZone;
            if (_stick)
                return origin + stick.normalized * Range;

            return _camera.ScreenToWorldPoint(input.PointInput);
        }

        private float GetGap(Vector2 position, Vector2 origin)
        {
            if (!_stick)
                return Vector2.Distance(position, Point);

            Vector2 aimLine = Point - origin;
            float along = Mathf.Clamp01(Vector2.Dot(position - origin, aimLine) / aimLine.sqrMagnitude);
            return Vector2.Distance(position, origin + aimLine * along);
        }

        private bool CanAim(IPossessable target, Vector2 origin)
        {
            if (target == null || ReferenceEquals(target, controller.Host) || !target.GameObject.activeInHierarchy)
                return false;

            if ((controller.EnemyMask.value & (1 << target.GameObject.layer)) == 0 || !target.CanPossess)
                return false;

            Vector2 position = target.GameObject.transform.position;
            if ((position - origin).sqrMagnitude > Range * Range)
                return false;

            if (GetGap(position, origin) >= snapRadius)
                return false;

            return !Physics2D.Linecast(origin, position, wallMask);
        }
    }
}
