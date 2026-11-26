using UnityEngine;
using EnemyBase = WorkFolder.LSO._Scripts.Enemy.Enemy;

namespace WorkFolder.LSO._Scripts.Enemy.Modules
{
    public sealed class ShieldPlate : MonoBehaviour
    {
        private EnemyBase _enemy;
        private Vector3 _offset;

        private void Awake()
        {
            _enemy = GetComponentInParent<EnemyBase>();
            _offset = transform.localPosition;
        }

        private void LateUpdate()
        {
            Vector3 offset = _offset;
            offset.x = Mathf.Abs(offset.x) * Mathf.Sign(_enemy.Renderer.FacingDirection.x);
            transform.localPosition = offset;
        }
    }
}
