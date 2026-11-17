using System.Collections.Generic;
using CombatSystem;
using DevLib.ModuleSystem;
using UnityEngine;
using WorkFolder.LSO._Scripts.Enemy.Data;
using WorkFolder.LSO._Scripts.Enemy.Interfaces;
using WorkFolder.LSO._Scripts.Trap;
using WorkFolder.SUH._Scripts.Possession;
using EnemyBase = WorkFolder.LSO._Scripts.Enemy.Enemy;
using PlayerBody = WorkFolder.SUH._Scripts.Player.Player;

namespace WorkFolder.LSO._Scripts.Enemy.Modules
{
    public sealed class PossessionTarget : MonoModule, IPossessionTarget, IAfterInitModule
    {
        [SerializeField] private Collider2D headZone;
        [SerializeField] private int possessedLayer;

        private readonly HashSet<Collider2D> _players = new();
        private EnemyBase _enemy;
        private IControllableBody _body;
        private IHealth _hostHealth;
        private int _originLayer;
        private float _timer;

        public PlayerBody Player { get; private set; }
        public IHealth HostHealth => _hostHealth;
        
        public bool IsPossessed { get; private set; }
        public bool CanPossess => GetBlockReason() == null;
        public GameObject GameObject => _enemy.gameObject;
        public IControllableBody Body => _body;
        public Vector2 ExitCenter => _enemy.transform.position;
        public Vector2 ExitVelocity => _enemy.Rule.exitBounce;
        public float RemainRatio => !IsPossessed ? 0f : _enemy.Data.possessTime > 0f
            ? Mathf.Clamp01(_timer / _enemy.Data.possessTime) : 1f;

        private void Update()
        {
            if (!IsPossessed)
                return;

            if (_enemy.Data.dieOnPossess)
            {
                _enemy.Kill();
                return;
            }

            if (_enemy.Data.possessTime > 0f)
            {
                _timer = Mathf.Max(0f, _timer - Time.deltaTime);
                if (_timer <= 0f)
                {
                    _enemy.Kill();
                    return;
                }
            }
        }

        private void OnDisable() => _players.Clear();

        public string GetBlockReason()
        {
            if (IsPossessed) return "이미 빙의 중";
            if (!headZone.isActiveAndEnabled) return "머리 트리거 꺼짐";

            _players.RemoveWhere(collider => collider == null || !collider.isActiveAndEnabled);
            if (_players.Count == 0) return "머리에 안 닿음";

            foreach (EnemyStateType blocked in _enemy.Data.possessBlocked)
                if (_enemy.State == blocked)
                    return "빙의 불가 상태";

            if (_enemy.IsGuarding) return "방패";
            if (_enemy.PossessLocked) return "잠김";

            return null;
        }

        public void AfterInit()
        {
            _enemy = (EnemyBase)Owner;
            _body = new EnemyControlBody(_enemy);
        }

        public void OnPossessed(PlayerBody player, IHealth hostHealth)
        {
            if (!CanPossess)
                return;

            Player = player;
            _hostHealth = hostHealth;
            _timer = _enemy.Data.possessTime;
            IsPossessed = true;
            _originLayer = _enemy.gameObject.layer;
            _enemy.ChangeState(EnemyStateType.Possessed);
            _enemy.gameObject.layer = possessedLayer;
            headZone.enabled = false;
            _players.Clear();
        }

        public void OnReleased()
        {
            if (!IsPossessed)
                return;

            Clear();
            _enemy.HandleReleased();
        }

        public void Clear()
        {
            if (!IsPossessed)
                return;

            _players.Clear();
            headZone.enabled = true;
            _enemy.gameObject.layer = _originLayer;
            _hostHealth = default;
            _timer = 0f;
            IsPossessed = false;
        }

        public void ForceRelease()
        {
            PossessionController controller = Player.GetModule<TrapResolver>().Controller;
            if (!controller.TryRelease())
                controller.ForceRelease(ExitCenter);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            TrackPlayer(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            TrackPlayer(other);
        }

        private void TrackPlayer(Collider2D other)
        {
            var player = other.GetComponentInParent<PlayerBody>();
            if (player != null && player.isActiveAndEnabled)
                _players.Add(other);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            _players.Remove(other);
        }
    }
}
