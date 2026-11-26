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
        [field: SerializeField] public float launchSpeed { get; private set; } = 31.25f;
        [field: SerializeField] public float launchTime { get; private set; } = 0.6f;
        [field: SerializeField] public float hitSpeedScale { get; private set; } = 0.9f;
        [field: SerializeField] public float hitFlyTime { get; private set; } = 0.48f;
        [field: SerializeField] public float bounceTime { get; private set; } = 0.25f;
        [field: SerializeField] public int maxBounce { get; private set; } = 5;
        [field: SerializeField] public float hitPadding { get; private set; } = 0.125f;
        [field: SerializeField] public float contactOverlap { get; private set; } = 0.125f;
        [field: SerializeField] public float blastRadius { get; private set; } = 4.6875f;
        [field: SerializeField] public float blastSpeed { get; private set; } = 28.125f;
        [field: SerializeField] public float recoilRadius { get; private set; } = 4.6875f;
        [field: SerializeField] public float recoilSpeed { get; private set; } = 12.5f;
        [field: SerializeField] public float recoilLift { get; private set; } = 6.25f;
    }
}
