using UnityEngine;

namespace WorkFolder.LSO._Scripts.Enemy.Data
{
    [CreateAssetMenu(fileName = "New Enemy SO", menuName = "SO/Enemy/Enemy Data", order = 0)]
    public sealed class EnemySO : ScriptableObject
    {
        [field: SerializeField] public bool startEmpty { get; private set; }
        [field: SerializeField] public LeaveEffect leaveEffect { get; private set; } = LeaveEffect.Throw;
        [field: SerializeField] public float aimRange { get; private set; } = 9.375f;
        [field: SerializeField] public bool keepMomentum { get; private set; }
        [field: SerializeField] public float momentumTime { get; private set; } = .4f;
        [field: SerializeField] public bool explodeOnHit { get; private set; }
        [field: SerializeField] public bool boxDetection { get; private set; }
        [field: SerializeField] public EnemyStateType idleState { get; private set; } = EnemyStateType.Idle;
        [field: SerializeField] public float sightRange { get; private set; } = 5f;
        [field: SerializeField] public float sightAngle { get; private set; } = 50f;
        [field: SerializeField] public float sightHeight { get; private set; } = 2.5f;
        [field: SerializeField] public float attackRange { get; private set; }
        [field: SerializeField] public float attackOffset { get; private set; }
        [field: SerializeField] public float telegraphTime { get; private set; } = 0.6f;
        [field: SerializeField] public float moveSpeed { get; private set; }
        [field: SerializeField] public float jumpPower { get; private set; }
        [field: SerializeField] public bool canJump { get; private set; } = true;
        [field: SerializeField, Range(0f, 1f)] public float sinkScale { get; private set; } = .45f;
        [field: SerializeField] public float minFlyHeight { get; private set; } = 1.5f;
        [field: SerializeField] public float flyTime { get; private set; } = 3f;
        [field: SerializeField] public float walkSpeed { get; private set; } = 3.125f;
        [field: SerializeField] public float edgeCheckX { get; private set; } = .6f;
        [field: SerializeField] public float edgeCheckDown { get; private set; } = 1f;
        [field: SerializeField] public int maxHp { get; private set; }
        [field: SerializeField] public float headZoneSize { get; private set; }
        [field: SerializeField] public float contactDamage { get; private set; } = 1f;
        [field: SerializeField] public EnemyStateType[] possessBlocked { get; private set; } = new EnemyStateType[0];
        [field: SerializeField] public bool dieOnRelease { get; private set; } = true;
        [field: SerializeField] public bool dieOnPossess { get; private set; }
        [field: SerializeField] public float possessTime { get; private set; }
        [field: SerializeField] public bool possessLocked { get; private set; } = false;
        [field: SerializeField] public bool frontGuard { get; private set; } = false;
        [field: SerializeField] public bool invincible { get; private set; }
        [field: SerializeField] public bool startGuarding { get; private set; }
        [field: SerializeField] public float guardTurnTime { get; private set; } = 0.8f;
        [field: SerializeField] public float feintGap { get; private set; } = 0.3f;
        [field: SerializeField] public float hoverAmplitude { get; private set; } = 0.25f;
        [field: SerializeField] public float hoverSpeed { get; private set; } = 2f;
        [field: SerializeField] public RespawnRule respawnRule { get; private set; } = RespawnRule.OnRoomReenter;
    }
}
