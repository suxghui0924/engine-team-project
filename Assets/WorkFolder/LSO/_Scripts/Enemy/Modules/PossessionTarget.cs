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

        public string GetBlockReason()
        {
            if (IsPossessed) return "이미 빙의 중";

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
            Vector2 velocity = _enemy.Mover.Velocity;
            IsPossessed = true;
            _originLayer = _enemy.gameObject.layer;
            _enemy.ChangeState(EnemyStateType.Possessed);
            if (_enemy.Data.keepMomentum && _enemy.Mover is EnemyMover mover)
                mover.InheritVelocity(velocity);
            _enemy.gameObject.layer = possessedLayer;
            headZone.enabled = false;
        }

        public void OnReleased()
        {
            if (!IsPossessed)
                return;

            Clear();
            _enemy.HandleReleased();
        }

        public void Leave(Vector2 direction, IPossessable next)
        {
            if (!IsPossessed)
                return;

            Clear();
            if (_enemy.Data.leaveEffect == LeaveEffect.Blast)
            {
                _enemy.Explode(next);
                return;
            }

            if (_enemy.Data.leaveEffect == LeaveEffect.Recoil)
                _enemy.PushEmpty(next);

            _enemy.Launcher.Launch(direction.normalized * _enemy.Rule.launchSpeed, _enemy.Rule.launchTime);
        }

        public void Clear()
        {
            if (!IsPossessed)
                return;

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
    }
}
