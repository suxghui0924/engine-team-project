using System.Collections.Generic;
using CombatSystem;
using UnityEngine;
using WorkFolder.Chaehee._Scripts.RoomSystem;
using WorkFolder.LSO._Scripts.Enemy.Interfaces;
using WorkFolder.SUH._Scripts.Player;
using WorkFolder.SUH._Scripts.Possession;

namespace WorkFolder.LSO._Scripts.InteractableObject.Rope
{
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class SwingRope : MonoBehaviour, IPossessable, IControllableBody, IRoomResettable
    {
        [SerializeField] private Transform camTarget;
        [SerializeField] private float length = 3f;
        [SerializeField] private RopeSO data;

        public event System.Action<float> OnSwingLimit;

        private readonly HashSet<Collider2D> _players = new();
        private float _angle;
        private float _angVel;
        private float _pushInput;
        private bool _isPossessed;
        private bool _atLimit;

        public bool IsPossessed => _isPossessed;
        public bool CanPossess => GetBlockReason() == null;
        public GameObject GameObject => gameObject;
        public IControllableBody Body => this;
        public Transform CameraTarget => camTarget;
        public Vector2 ExitCenter =>
            (Vector2)transform.position + new Vector2(Mathf.Sin(_angle), -Mathf.Cos(_angle)) * length;

        public Vector2 ExitVelocity
        {
            get
            {
                Vector2 tangent = new(Mathf.Cos(_angle), Mathf.Sin(_angle));
                float speed = _angVel * length * data.LaunchBoost;
                Vector2 velocity = tangent * speed;
                if (velocity.magnitude >= data.MinLaunchSpeed)
                    return velocity;

                if (velocity.sqrMagnitude > .0001f)
                    return velocity.normalized * data.MinLaunchSpeed;

                Vector2 launchDirection = new(Mathf.Sin(_angle), Mathf.Cos(_angle));
                return launchDirection.normalized * data.MinLaunchSpeed;
            }
        }

        private void Awake()
        {
            if (!HasTriggerZone())
                Debug.LogError("트리거 없음", this);
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            float accel = -(data.SwingGravity / length) * Mathf.Sin(_angle) + _pushInput * data.PushAccel;
            _angVel = Mathf.Clamp((_angVel + accel * dt) * data.Damping, -data.MaxAngVel, data.MaxAngVel);
            float nextAngle = _angle + _angVel * dt;
            float limit = data.MaxAngle * Mathf.Deg2Rad;
            _angle = Mathf.Clamp(nextAngle, -limit, limit);
            if (nextAngle != _angle)
            {
                _angVel = 0f;
                if (!_atLimit)
                    OnSwingLimit?.Invoke(Mathf.Sign(_angle) * data.MaxAngle);
                _atLimit = true;
            }
            else
                _atLimit = false;

            transform.localRotation = Quaternion.Euler(0f, 0f, _angle * Mathf.Rad2Deg);
        }

        private void OnDisable()
        {
            _players.Clear();
            _pushInput = 0f;
            _isPossessed = false;
        }

        private void OnTriggerEnter2D(Collider2D other) => TrackPlayer(other);

        private void OnTriggerStay2D(Collider2D other) => TrackPlayer(other);

        private void OnTriggerExit2D(Collider2D other) => _players.Remove(other);

        public string GetBlockReason()
        {
            if (_isPossessed) return "이미 빙의 중";

            _players.RemoveWhere(collider => collider == null || !collider.isActiveAndEnabled);
            if (_players.Count == 0) return "줄에 안 닿음";

            return null;
        }

        public void OnPossessed(Player player, IHealth hostHealth)
        {
            _isPossessed = true;
            _players.Clear();
            _angVel += player.Movement.Velocity.x / length;
        }

        public void OnReleased()
        {
            _isPossessed = false;
            _players.Clear();
        }

        public void ResetForRoom()
        {
            _angle = 0f;
            _angVel = 0f;
            _pushInput = 0f;
            _isPossessed = false;
            _atLimit = false;
            _players.Clear();
            transform.localRotation = Quaternion.identity;
        }

        public void SetMove(Vector2 direction) => _pushInput = _isPossessed ? direction.x : 0f;

        public void PressJump() { }
        public void ReleaseJump() { }
        public void PressDash() { }
        public void PressAttack() { }

        public void OnControlGained() { }

        public void OnControlLost() => _pushInput = 0f;

        private void TrackPlayer(Collider2D other)
        {
            Player player = other.GetComponentInParent<Player>();
            if (player != null && player.isActiveAndEnabled)
                _players.Add(other);
        }

        private bool HasTriggerZone()
        {
            foreach (Collider2D zone in GetComponents<Collider2D>())
                if (zone.isTrigger)
                    return true;

            return false;
        }
    }
}
