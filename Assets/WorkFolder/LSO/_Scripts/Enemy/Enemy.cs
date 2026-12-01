using CombatSystem;
using System.Collections.Generic;
using DevLib.FsmSystem.Runtime;
using DevLib.ModuleSystem;
using SkillSystem;
using UnityEngine;
using WorkFolder.LSO._Scripts.CameraSystem;
using WorkFolder.LSO._Scripts.Enemy.Data;
using WorkFolder.LSO._Scripts.Enemy.Interfaces;
using WorkFolder.LSO._Scripts.Enemy.Modules;
using WorkFolder.Chaehee._Scripts.RoomSystem;
using WorkFolder.SUH._Scripts.Agent.Interface;

namespace WorkFolder.LSO._Scripts.Enemy
{
    public sealed class Enemy : ModuleOwner, IDamageable, ICameraState, IRoomResettable
    {
        private const float StableSpeed = 0.5f;
        private static readonly List<Enemy> _activeBodies = new();

        [SerializeField] private EnemySO data;
        [SerializeField] private EnemyRuleSO rule;
        [SerializeField] private StateListSO stateList;

        private StateMachine _fsm;
        private float _stunTimer;
        private Vector3 _homeLocal;
        private Camera _camera;
        private ContactFilter2D _playerFilter;
        private ContactFilter2D _enemyFilter;
        private bool _inView = true;
        private bool _dead;
        private bool _killPending;
        private bool _emptyFallback;

        public event System.Action<EnemyStateType> StateChanged;
        public event System.Action Died;
        public event System.Action Respawned;
        public event System.Action GuardBlocked;
        public event System.Action KnockedOut;

        public EnemySO Data => data;
        public static IReadOnlyList<Enemy> ActiveBodies => _activeBodies;
        public EnemyRuleSO Rule => rule;
        public Vector2 HomePos => transform.position + _homeLocal - transform.localPosition;

        public IEnemySensor Sensor { get; private set; }
        public IMover Mover { get; private set; }
        public IEnemyJumper Jumper { get; private set; }
        public IEnemyRenderer Renderer { get; private set; }
        public IEnemySkillModule SkillModule { get; private set; }
        public IHealth Health { get; private set; }
        public IPossessionTarget Possession { get; private set; }
        public EnemyLauncher Launcher { get; private set; }
        public ILaunchReceiver LaunchReceiver { get; private set; }
        public Transform CameraTarget { get; private set; }
        public ISkill SelectedSkill { get; private set; }
        public EnemyStateType State { get; private set; }

        public bool IsPossessed => Possession.IsPossessed;
        public bool IsEmpty => State == EnemyStateType.Empty;
        public bool IsTransported { get; set; }
        public bool IsGuarding { get; set; }
        public bool PossessLocked { get; set; }
        public bool HazardImmune { get; set; }
        public bool KeepOnRelease { get; set; }
        public ContactFilter2D HitFilter => IsPossessed ? _enemyFilter : _playerFilter;

        public float VerticalVelocity => Mover.Velocity.y;
        public bool IsStable => Mathf.Abs(Mover.Velocity.y) < StableSpeed;
        public bool IsFacingRight => Renderer.FacingDirection.x > 0f;

        public Vector2 ToTarget => (Vector2)Sensor.Target.position - (Vector2)transform.position;
        public Vector2 ToHome => HomePos - (Vector2)transform.position;

        protected override void Awake()
        {
            base.Awake();

            _homeLocal = transform.localPosition;
            _camera = Camera.main;
            _playerFilter.SetLayerMask(rule.playerMask);
            _playerFilter.useTriggers = true;
            _enemyFilter.SetLayerMask(rule.enemyMask);
            _enemyFilter.useTriggers = true;
            IsGuarding = data.startGuarding;
            PossessLocked = data.possessLocked;
            Health.OnDead += Kill;
            
            _fsm = new StateMachine(gameObject, stateList.states);
            ChangeState(data.startEmpty ? EnemyStateType.Empty : DefaultState);
        }

        private void OnEnable() => _activeBodies.Add(this);

        private void OnDisable() => _activeBodies.Remove(this);

        private void Update()
        {
            if (_stunTimer > 0f)
            {
                _stunTimer -= Time.deltaTime;
                return;
            }

            if (SkillModule.CurrentSkill is { IsUsing: true } activeSkill)
                activeSkill.OnUpdateSkill();

            if (_dead || IsPossessed || IsTransported)
                return;

            bool inView = IsInView();
            if (_inView && !inView)
            {
                Mover.StopImplement();
                Sensor.ClearTarget();
            }

            _inView = inView;
            if (!inView)
                return;

            Sensor.Tick(Time.deltaTime);
            if (!_emptyFallback)
                _fsm.UpdateMachine();
        }

        private void OnDestroy() => Health.OnDead -= Kill;

        private void OnValidate() => GetComponentInChildren<IHealth>().SetMaxHealth(data.maxHp);

        protected override void InitializeModules()
        {
            base.InitializeModules();

            Sensor = GetModule<IEnemySensor>();
            Mover = GetModule<IMover>();
            Jumper = GetModule<IEnemyJumper>();
            Renderer = GetModule<IEnemyRenderer>();
            SkillModule = GetModule<IEnemySkillModule>();
            Health = GetModule<IHealth>();
            Possession = GetModule<IPossessionTarget>();
            Launcher = GetModule<EnemyLauncher>();
            LaunchReceiver = GetModule<ILaunchReceiver>();
            CameraTarget = GetComponentInChildren<CamTargetDriver>().transform;
        }

        public void ChangeState(EnemyStateType type)
        {
            State = type;
            if (data.startGuarding)
                IsGuarding = type is EnemyStateType.Idle or EnemyStateType.Detect or EnemyStateType.Chase or EnemyStateType.Return;
            _emptyFallback = type == EnemyStateType.Empty && !HasState(type);
            if (_emptyFallback)
            {
                Mover.StopImplement();
                Sensor.ClearTarget();
                Renderer.RenderClip(GetStateHash(EnemyStateType.Idle));
                StateChanged?.Invoke(type);
                return;
            }

            _fsm.ChangeState((int)type);
            StateChanged?.Invoke(type);
        }

        public void SelectSkill(ISkill skill) => SelectedSkill = skill;

        public bool Allows(SkillUse use) => use == SkillUse.Both ||
            (IsPossessed ? use == SkillUse.Possessed : use == SkillUse.Normal);

        public int GetStateHash(EnemyStateType type)
        {
            foreach (StateSO state in stateList.states)
                if (state.assetIndex == (int)type)
                    return state.animHash.HashValue;

            return 0;
        }

        public EnemyStateType DefaultState => data.idleState;

        public void ApplyHitStun()
        {
            Mover.StopImplement();
            _stunTimer = rule.hitStunTime;
        }

        public void ApplyDamage(DamageData damageData, Vector2 hitPoint, Vector2 hitDirection, Vector2 hitNormal)
        {
            if (data.invincible)
                return;

            if (IsPossessed)
            {
                Kill();
                return;
            }

            if (State == EnemyStateType.Launched)
                return;

            if (Blocks(hitDirection))
            {
                GuardBlocked?.Invoke();
                return;
            }

            Launcher.Launch(hitDirection.normalized * rule.launchSpeed * rule.hitSpeedScale, rule.hitFlyTime);
        }

        public bool Blocks(Vector2 velocity) => data.frontGuard && velocity.x * Renderer.FacingDirection.x < 0f &&
            Mathf.Abs(velocity.y) < 1.5f * Mathf.Abs(velocity.x);

        public bool TryBlast(Vector2 center)
        {
            if (_dead || IsPossessed || State == EnemyStateType.Launched)
                return false;

            Bounds bounds = Launcher.BodyBounds;
            float radius = Mathf.Max(bounds.size.x, bounds.size.y) * 0.5f + rule.blastRadius;
            Vector2 direction = (Vector2)bounds.center - center;
            if (direction.magnitude > radius)
                return false;

            Launcher.Launch(direction.normalized * rule.blastSpeed, rule.hitFlyTime);
            return true;
        }

        public void HandleKnockedOut() => KnockedOut?.Invoke();

        public void PushEmpty(IPossessable next)
        {
            Vector2 center = Launcher.BodyBounds.center;
            foreach (Enemy target in _activeBodies)
            {
                if (ReferenceEquals(target, this) || ReferenceEquals(target.Possession, next) ||
                    !target.IsEmpty || target.IsPossessed || target.IsTransported)
                    continue;

                Vector2 offset = (Vector2)target.Launcher.BodyBounds.center - center;
                if (offset.sqrMagnitude > rule.recoilRadius * rule.recoilRadius)
                    continue;

                target.GetComponent<Rigidbody2D>().linearVelocity =
                    new Vector2(Mathf.Sign(offset.x) * rule.recoilSpeed, rule.recoilLift);
            }
        }

        public void Explode(IPossessable next = default)
        {
            Vector2 center = Launcher.BodyBounds.center;
            foreach (Enemy target in _activeBodies)
                if (!ReferenceEquals(target, this) && !ReferenceEquals(target.Possession, next))
                    target.TryBlast(center);

            Die();
        }

        public void ResetForRoom() => Respawn();

        public void Kill()
        {
            if (_dead)
                return;

            if (IsPossessed)
            {
                _killPending = true;
                Possession.ForceRelease();
                return;
            }

            Die();
        }

        public void HandleReleased()
        {
            if (_killPending || (data.dieOnRelease && !KeepOnRelease))
            {
                Die();
                return;
            }

            ChangeState(EnemyStateType.Empty);
        }

        public void Respawn()
        {
            if (_dead && data.respawnRule == RespawnRule.NoRespawn)
                return;

            Possession.Clear();
            _dead = false;
            _killPending = false;
            IsGuarding = data.startGuarding;
            PossessLocked = data.possessLocked;
            HazardImmune = false;
            KeepOnRelease = false;
            IsTransported = false;
            _inView = true;
            transform.localPosition = _homeLocal;
            _stunTimer = 0f;
            gameObject.SetActive(true);

            Mover.StopImplement();
            Sensor.ClearTarget();
            Health.Revive();
            if (SkillModule.CurrentSkill is { IsUsing: true } activeSkill)
                activeSkill.StopSkill();

            Respawned?.Invoke();
            ChangeState(data.startEmpty ? EnemyStateType.Empty : DefaultState);
        }

        private bool HasState(EnemyStateType type)
        {
            foreach (StateSO state in stateList.states)
                if (state.assetIndex == (int)type)
                    return true;

            return false;
        }

        private bool IsInView()
        {
            Vector2 offset = transform.position - _camera.transform.position;
            float height = _camera.orthographicSize;
            return Mathf.Abs(offset.x) <= height * _camera.aspect + rule.activeMargin &&
                   Mathf.Abs(offset.y) <= height + rule.activeMargin;
        }

        private bool IsFrontHit(Vector2 direction) => Vector2.Dot(direction, Renderer.FacingDirection) < 0f;

        public void Die()
        {
            if (_dead)
                return;

            _dead = true;
            if (SkillModule.CurrentSkill is { IsUsing: true } activeSkill)
                activeSkill.StopSkill();

            Mover.StopImplement();
            ChangeState(EnemyStateType.Idle);
            Died?.Invoke();
            gameObject.SetActive(false);
        }
    }
}
