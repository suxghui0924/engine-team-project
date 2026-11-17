using UnityEngine;

namespace WorkFolder.LSO._Scripts.Enemy.Data
{
    [CreateAssetMenu(fileName = "New Enemy Rule SO", menuName = "SO/Enemy/Enemy Rule", order = 0)]
    public sealed class EnemyRuleSO : ScriptableObject
    {
        [field: SerializeField] public float detectDelay { get; private set; } = 0.5f;
        [field: SerializeField] public float chaseKeepTime { get; private set; } = 3f;
        [field: SerializeField] public float hitStunTime { get; private set; } = 0.2f;
        [field: SerializeField] public float recoverTime { get; private set; } = 1f;
        [field: SerializeField] public float emptyBodyTime { get; private set; } = 0.5f;
        [field: SerializeField] public float attackTimeout { get; private set; } = 5f;
        [field: SerializeField] public float contactInterval { get; private set; } = 1f;
        [field: SerializeField] public float activeMargin { get; private set; } = 2f;
        [field: SerializeField] public Vector2 exitBounce { get; private set; } = new(0f, 8f);
        [field: SerializeField] public LayerMask playerMask { get; private set; } = 1 << 8;
        [field: SerializeField] public LayerMask enemyMask { get; private set; } = 1 << 9;
    }
}
