using UnityEngine;
using WorkFolder.SUH._Scripts.Possession;
using WorkFolder.LSO._Scripts.Enemy.Interfaces;
using EnemyBase = WorkFolder.LSO._Scripts.Enemy.Enemy;
using PlayerBody = WorkFolder.SUH._Scripts.Player.Player;

namespace WorkFolder.LSO._Scripts.Enemy.Modules
{
    public sealed class PreemptCom : MonoBehaviour
    {
        [SerializeField] private PossessionController controller;
        [SerializeField] private PlayerBody player;
        [SerializeField] private float searchRange = 12f;
        [SerializeField] private float moveSpeed = 7.5f;
        [SerializeField] private float attachRange = .5f;

        private EnemyBase _target;

        private void Update()
        {
            if (!HasTarget())
                _target = FindTarget();
            if (!HasTarget())
                return;

            transform.position = Vector2.MoveTowards(transform.position, _target.transform.position,
                moveSpeed * Time.deltaTime);
            if (Vector2.Distance(transform.position, _target.transform.position) > attachRange)
                return;

            _target.ChangeState(_target.DefaultState);
            gameObject.SetActive(false);
        }

        private bool HasTarget()
        {
            foreach (EnemyBase body in EnemyBase.ActiveBodies)
                if (ReferenceEquals(body, _target))
                    return body.IsEmpty && !body.IsPossessed && !body.IsTransported;

            return false;
        }

        private EnemyBase FindTarget()
        {
            Vector2 origin = controller.BodyPosition;
            float facing = controller.Host is IPossessionTarget host
                ? host.GameObject.GetComponent<EnemyBase>().Renderer.FacingDirection.x
                : player.IsFacingRight ? 1f : -1f;
            float closest = searchRange * searchRange;
            EnemyBase nearest = default;
            foreach (EnemyBase body in EnemyBase.ActiveBodies)
            {
                if (!body.IsEmpty || body.IsPossessed || body.IsTransported)
                    continue;

                Vector2 offset = (Vector2)body.transform.position - origin;
                if (offset.x * facing < 0f || offset.sqrMagnitude > closest)
                    continue;

                closest = offset.sqrMagnitude;
                nearest = body;
            }

            return nearest;
        }
    }
}
