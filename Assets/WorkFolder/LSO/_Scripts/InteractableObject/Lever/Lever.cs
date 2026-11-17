using System.Collections.Generic;
using CombatSystem;
using UnityEngine;
using WorkFolder.Chaehee._Scripts.RoomSystem;
using WorkFolder.LSO._Scripts.Enemy.Interfaces;
using WorkFolder.SUH._Scripts.Player;
using WorkFolder.SUH._Scripts.Possession;

namespace WorkFolder.LSO._Scripts.InteractableObject.Lever
{
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class Lever : MonoBehaviour, IPossessable, IControllableBody, IRoomResettable
    {
        private const float InputThreshold = .5f;

        public event System.Action<bool> OnValueChange;

        [SerializeField] private bool startOn;

        private readonly HashSet<Collider2D> _players = new();
        private bool _inputReady;
        private bool _isLeverOn;
        private bool _isPossessed;

        public bool IsOn => _isLeverOn;
        public bool IsPossessed => _isPossessed;
        public bool CanPossess => GetBlockReason() == null;
        public GameObject GameObject => gameObject;
        public IControllableBody Body => this;
        public Vector2 ExitCenter => transform.position;
        public Vector2 ExitVelocity => Vector2.zero;
        public Transform CameraTarget => transform;

        private void Awake()
        {
            _isLeverOn = startOn;
            if (!HasTriggerZone())
                Debug.LogError("트리거 없음", this);
        }

        private void OnDisable() => _players.Clear();

        private void OnTriggerEnter2D(Collider2D other) => TrackPlayer(other);

        private void OnTriggerStay2D(Collider2D other) => TrackPlayer(other);

        private void OnTriggerExit2D(Collider2D other) => _players.Remove(other);

        public string GetBlockReason()
        {
            if (_isLeverOn) return "이미 켜짐";
            if (_isPossessed) return "이미 빙의 중";

            _players.RemoveWhere(collider => collider == null || !collider.isActiveAndEnabled);
            if (_players.Count == 0) return "레버에 안 닿음";

            return null;
        }

        public void OnPossessed(Player player, IHealth hostHealth)
        {
            _isPossessed = true;
            _players.Clear();
        }

        public void OnReleased()
        {
            _isPossessed = false;
            _players.Clear();
        }

        public void ResetForRoom()
        {
            _isPossessed = false;
            _players.Clear();
        }

        public void SetMove(Vector2 direction)
        {
            int pushed = Mathf.Abs(direction.x) < InputThreshold ? 0 : (int)Mathf.Sign(direction.x);
            
            //전에 누르던 키
            if (!_inputReady)
            {
                if (pushed != 0)
                    return;

                _inputReady = true;
            }

            if (pushed > 0)
                TurnOn();
        }

        public void PressJump() { }
        public void ReleaseJump() { }
        public void PressDash() { }

        public void PressAttack() { }

        public void OnControlGained() => _inputReady = false;

        public void OnControlLost() { }

        private void TurnOn()
        {
            if (_isLeverOn)
                return;

            _isLeverOn = true;
            OnValueChange?.Invoke(true);
        }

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
