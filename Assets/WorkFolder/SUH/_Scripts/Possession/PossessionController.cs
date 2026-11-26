using UnityEngine;

using System;
using System.Collections.Generic;
using DevLib.InputSO;
using SkillSystem;
using WorkFolder.LSO._Scripts.CameraSystem;
using WorkFolder.LSO._Scripts.Enemy.Data;
using WorkFolder.LSO._Scripts.Enemy.Interfaces;
using WorkFolder.LSO._Scripts.Possession;
using WorkFolder.LSO._Scripts.Trap;
using EnemyBody = WorkFolder.LSO._Scripts.Enemy.Enemy;
using PlayerBody = WorkFolder.SUH._Scripts.Player.Player;

namespace WorkFolder.SUH._Scripts.Possession
{
    [DefaultExecutionOrder(-50)]
    public sealed class PossessionController : MonoBehaviour
    {
        [SerializeField] private PlayerBody player;
        [SerializeField] private FollowObject cameraFollow;
        [SerializeField] private PossessionAim aim;
        [SerializeField] private LayerMask enemyMask = 1 << 9;
        [SerializeField] private LayerMask exitBlockingMask = ~0;
        [SerializeField, Min(.01f)] private float exitClearance = .1f;
        [SerializeField, Min(0f)] private float launchControlDelay = .25f;
        [SerializeField, Min(.01f)] private float dashTime = .12f;

        public IControllableBody CurrentBody { get; private set; }
        public IPossessable Host => _possessable;
        public LayerMask EnemyMask => enemyMask;
        public bool IsPossessing => _possessable != null;
        public bool IsDashing => _dashTarget != null;
        public bool IsReady => _connected && !_dead && !IsDashing;
        public Vector2 BodyPosition => IsPossessing ? _possessedObject.transform.position : player.transform.position;
        public event Action<IControllableBody> ControlChanged;
        public event System.Action PlayerDied;

        private InputSO _input;
        private IPossessable _possessable;
        private IControllableBody _possessedBody;
        private GameObject _possessedObject;
        private IPossessable _dashTarget;
        private Rigidbody2D _body;
        private readonly List<Collider2D> _exitHits = new();
        private Vector3 _entryPosition;
        private Vector3 _bodyCenterOffset;
        private Vector2 _bodySize;
        private Vector3 _dashStart;
        private float _dashTimer;
        private bool _connected;
        private bool _dead;

        private void Start() => Connect();
        private void OnEnable()
        {
            if (_input != null) Connect();
        }

        private void Connect()
        {
            if (_connected) return;

            if (transform.IsChildOf(player.transform))
            {
                Debug.LogError("플레이어 자식", this);
                enabled = false;
                return;
            }

            if (player.HasExternalController)
            {
                Debug.LogError("조종자 중복", this);
                enabled = false;
                return;
            }

            _input = player.Input;
            _body = player.GetComponent<Rigidbody2D>();
            player.GetModule<TrapResolver>().Bind(this);
            player.HasExternalController = true;
            _connected = true;
            _dead = false;
            _input.OnKeyPressJump += Jump;
            _input.OnKeyReleaseJump += ReleaseJump;
            _input.OnKeyPressDash += Dash;
            _input.OnKeyPressSkill += Attack;
            _input.OnKeyPressPossessionEnter += PressPossession;
            player.Health.OnDead += HandleDeath;
            SetBody(player);
        }

        private void OnDisable()
        {
            if (!_connected) return;
            _input.OnKeyPressJump -= Jump;
            _input.OnKeyReleaseJump -= ReleaseJump;
            _input.OnKeyPressDash -= Dash;
            _input.OnKeyPressSkill -= Attack;
            _input.OnKeyPressPossessionEnter -= PressPossession;
            if (player != null)
            {
                StopDash();
                player.Health.OnDead -= HandleDeath;
                if (IsPossessing) ReturnToPlayer(_entryPosition);
                CurrentBody?.OnControlLost();
                player.HasExternalController = false;
            }
            CurrentBody = null;
            _connected = false;
        }

        private void FixedUpdate()
        {
            if (!_connected || _dead) return;
            if (IsDashing)
            {
                UpdateDash();
                return;
            }
            if (IsPossessing && (_possessedObject == null ||
                !_possessedObject.activeInHierarchy || !_possessable.IsPossessed))
            {
                ReturnToPlayer(_entryPosition);
            }
            CurrentBody?.SetMove(_input.MovementInput);
        }

        private void Jump() { if (!_dead && !IsDashing) CurrentBody?.PressJump(); }
        private void ReleaseJump() { if (!_dead && !IsDashing) CurrentBody?.ReleaseJump(); }
        private void Dash()
        {
            if (_dead || IsDashing) return;
            CurrentBody?.SetMove(_input.MovementInput);
            CurrentBody?.PressDash();
        }
        private void Attack() { if (!_dead && !IsDashing) CurrentBody?.PressAttack(); }

        private void PressPossession()
        {
            if (!IsReady) return;
            IPossessable target = aim.Target;
            if (target == null)
            {
                if (IsPossessing && _possessable is not IPossessionTarget) TryRelease();
                return;
            }

            if (target is not IPossessionTarget)
            {
                if (!IsPossessing) TryPossess(target);
                return;
            }

            if (IsPossessing) LeaveHost(target);
            StartDash(target);
        }

        private void LeaveHost(IPossessable target)
        {
            Vector3 position = _possessable.ExitCenter;
            position.z = _entryPosition.z;
            Vector2 away = (Vector2)_possessedObject.transform.position - (Vector2)target.GameObject.transform.position;
            ReturnToPlayer(position, away, target);
        }

        private void StartDash(IPossessable target)
        {
            _dashTarget = target;
            _dashTimer = dashTime;
            _dashStart = player.transform.position;
            _body.linearVelocity = Vector2.zero;
            _body.simulated = false;
        }

        private void UpdateDash()
        {
            IPossessable target = _dashTarget;
            if (!target.GameObject.activeInHierarchy || !target.CanPossess)
            {
                StopDash();
                return;
            }

            _dashTimer -= Time.fixedDeltaTime;
            Vector3 end = target.ExitCenter;
            end.z = _dashStart.z;
            player.transform.position = Vector3.Lerp(_dashStart, end, 1f - _dashTimer / dashTime);
            if (_dashTimer > 0f) return;

            StopDash();
            TryPossess(target);
        }

        private void StopDash()
        {
            if (!IsDashing) return;
            _dashTarget = null;
            _body.simulated = true;
            Physics2D.SyncTransforms();
        }

        public bool TryPossess(IPossessable target)
        {
            if (!_connected || _dead || IsPossessing || target == null ||
                !target.GameObject.activeInHierarchy || !target.CanPossess)
                return false;

            Bounds bounds = new Bounds(player.transform.position, Vector3.zero);
            bool hasBounds = false;
            foreach (var collider in player.GetComponentsInChildren<Collider2D>())
            {
                if (!collider.enabled || collider.isTrigger) continue;
                if (!hasBounds) { bounds = collider.bounds; hasBounds = true; }
                else bounds.Encapsulate(collider.bounds);
            }
            if (!hasBounds) return false;
            _bodySize = bounds.size;
            _bodyCenterOffset = bounds.center - player.transform.position;
            _entryPosition = player.transform.position;
            target.OnPossessed(player, player.Health);
            if (!target.IsPossessed) return false;

            _possessable = target;
            _possessedBody = target.Body;
            _possessedObject = target.GameObject;
            SetBody(_possessedBody);
            player.gameObject.SetActive(false);
            return true;
        }

        public void ForceRelease(Vector3 position)
        {
            if (!IsPossessing)
                return;

            ReturnToPlayer(position);
        }

        public void Revive()
        {
            if (!_dead)
                return;

            _dead = false;
            player.enabled = true;
            player.Health.Revive();
            SetBody(player);
        }

        public bool TryRelease()
        {
            if (!IsPossessing || _dead) return false;
            if (_possessedObject == null || !_possessedObject.activeInHierarchy)
            {
                ReturnToPlayer(_entryPosition);
                return true;
            }
            Bounds bounds = new Bounds(_possessable.ExitCenter, Vector3.zero);
            foreach (var collider in _possessedObject.GetComponentsInChildren<Collider2D>())
                if (collider.enabled && !collider.isTrigger) bounds.Encapsulate(collider.bounds);

            Vector3[] centers =
            {
                new Vector3(bounds.max.x + _bodySize.x * .5f + exitClearance, bounds.center.y),
                new Vector3(bounds.min.x - _bodySize.x * .5f - exitClearance, bounds.center.y),
                new Vector3(bounds.center.x, bounds.max.y + _bodySize.y * .5f + exitClearance)
            };
            var filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(exitBlockingMask);
            foreach (var center in centers)
            {
                Physics2D.OverlapBox(center, _bodySize, 0f, filter, _exitHits);
                if (_exitHits.Count > 0) continue;
                Vector3 position = center - _bodyCenterOffset;
                position.z = _entryPosition.z;
                ReturnToPlayer(position);
                return true;
            }
            return false;
        }

        private void ReturnToPlayer(Vector3 position, Vector2 throwDirection = default, IPossessable next = null)
        {
            var target = _possessable;
            var previous = _possessedBody;
            Vector2 exitVelocity = _possessedObject != null && throwDirection == Vector2.zero ? target.ExitVelocity : Vector2.zero;
            previous?.OnControlLost();
            if (_possessedObject != null && target.IsPossessed) ReleaseHost(target, throwDirection, next);
            _possessable = null;
            _possessedBody = null;
            _possessedObject = null;
            CurrentBody = null;
            if (player == null) return;
            player.transform.position = position;
            player.gameObject.SetActive(true);

            _body.linearVelocity = _dead ? Vector2.zero : exitVelocity;
            _body.angularVelocity = 0f;
            if (!_dead && exitVelocity != Vector2.zero)
                player.ApplyHitStun(launchControlDelay);
            if (_dead) player.enabled = false;
            SetBody(player);
        }

        private static void ReleaseHost(IPossessable target, Vector2 throwDirection, IPossessable next)
        {
            if (throwDirection != Vector2.zero && target is IPossessionTarget enemy)
                enemy.Leave(throwDirection, next);
            else
                target.OnReleased();
        }

        private void HandleDeath()
        {
            StopDash();
            _dead = true;
            if (IsPossessing) ReturnToPlayer(_entryPosition);
            CurrentBody?.OnControlLost();
            player.enabled = false;
            PlayerDied?.Invoke();
        }

        private void SetBody(IControllableBody body)
        {
            CurrentBody?.OnControlLost();
            CurrentBody = body;
            if (!_dead) body.OnControlGained();
            if (cameraFollow != null) cameraFollow.SetTarget(body.CameraTarget);
            ControlChanged?.Invoke(body);
        }
    }

    public sealed class EnemyControlBody : IControllableBody
    {
        public EnemyBody Enemy { get; }
        public bool IsAvailable => Enemy != null && Enemy.isActiveAndEnabled;
        public Transform CameraTarget => Enemy.CameraTarget;
        private readonly IVerticalMover _verticalMover;
        private readonly int _idleHash;
        private readonly int _walkHash;
        private readonly Rigidbody2D _rigidbody;
        private readonly List<RaycastHit2D> _groundHits = new();
        private bool _ascending;

        public EnemyControlBody(EnemyBody enemy)
        {
            Enemy = enemy;
            _verticalMover = enemy.GetModule<IVerticalMover>();
            _idleHash = enemy.GetStateHash(EnemyStateType.Idle);
            _walkHash = enemy.GetStateHash(EnemyStateType.Chase);
            _rigidbody = enemy.GetComponent<Rigidbody2D>();
        }

        public void SetMove(Vector2 direction)
        {
            if (!IsAvailable) return;
            if (Enemy.SkillModule.CurrentSkill is { IsUsing: true }) return;
            Enemy.Mover.MoveRigidbody(direction.x);
            Enemy.Renderer.SetMovementDirection(new Vector2(direction.x, 0f));
            if (!Enemy.Data.canJump)
                _verticalMover?.MoveVertical(_ascending ? 1f : -Enemy.Data.sinkScale);
            Enemy.Renderer.RenderClipIfNotPlaying(direction.sqrMagnitude > .0001f ? _walkHash : _idleHash);
        }
        public void PressJump()
        {
            if (!IsAvailable) return;
            if (!Enemy.Data.canJump)
            {
                _ascending = true;
                return;
            }

            if (_rigidbody == null ||
                _rigidbody.linearVelocity.y > .05f ||
                Enemy.SkillModule.CurrentSkill is { IsUsing: true }) return;
            var filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(Physics2D.GetLayerCollisionMask(Enemy.gameObject.layer));
            _rigidbody.Cast(Vector2.down, filter, _groundHits, .05f);
            foreach (var hit in _groundHits)
            {
                if (hit.normal.y <= .5f) continue;
                Enemy.Jumper?.Jump();
                break;
            }
        }
        public void ReleaseJump() => _ascending = false;
        public void PressDash() { }
        public void PressAttack()
        {
            if (!IsAvailable) return;
            if (Enemy.SkillModule.CurrentSkill is { IsUsing: true }) return;
            if (Enemy.SkillModule.TryFindUsableSkill(Enemy.gameObject, out ISkill skill))
                Enemy.SkillModule.UseSkill(skill.SkillData.skillIdHash, Enemy.gameObject);
        }
        public void OnControlGained() => OnControlLost();
        public void OnControlLost()
        {
            if (Enemy == null) return;
            _ascending = false;
            Enemy.Mover.StopImplement();
            _verticalMover?.MoveVertical(0f);
            if (Enemy.SkillModule.CurrentSkill is { IsUsing: true } skill) skill.StopSkill();
        }
    }
}
