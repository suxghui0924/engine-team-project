using DevLib.ModuleSystem;
using UnityEngine;
using WorkFolder.LSO._Scripts.Enemy.Data;
using WorkFolder.LSO._Scripts.Enemy.Interfaces;
using WorkFolder.LSO._Scripts.InteractableObject.Storage;
using EnemyBase = WorkFolder.LSO._Scripts.Enemy.Enemy;

namespace WorkFolder.LSO._Scripts.Enemy.Modules
{
    public sealed class Feeder : MonoModule, IAfterInitModule, ILaunchReceiver
    {
        [SerializeField] private Storage storage;
        [SerializeField] private Vector2 holdOffset = new(0f, 1f);
        [SerializeField] private float holdTime = .3f;
        [SerializeField] private float arcHeight = 2f;
        [SerializeField] private float throwGravity = 1f;

        private EnemyBase _enemy;
        private EnemyBase _held;
        private Rigidbody2D _body;
        private Behaviour _mover;
        private float _gravity;
        private float _timer;
        private bool _holding;
        private bool _moveEnabled;

        private void FixedUpdate()
        {
            if (!_holding)
                return;

            _body.position = (Vector2)_enemy.transform.position + holdOffset;
            _body.linearVelocity = Vector2.zero;
            _timer -= Time.fixedDeltaTime;
            if (_timer <= 0f)
                Throw();
        }

        private void OnDisable() => Release();

        private void OnDestroy()
        {
            _enemy.StateChanged -= HandleState;
            _enemy.Respawned -= Release;
        }

        public void AfterInit()
        {
            _enemy = (EnemyBase)Owner;
            _enemy.StateChanged += HandleState;
            _enemy.Respawned += Release;
        }

        public bool Receive(EnemyBase from, Vector2 velocity)
        {
            if (_holding || _enemy.State == EnemyStateType.Launched)
                return false;

            _held = from;
            _held.Launcher.StopLaunch();
            _held.ChangeState(EnemyStateType.Empty);
            _body = _held.GetComponent<Rigidbody2D>();
            _mover = (Behaviour)_held.Mover;
            _moveEnabled = _mover.enabled;
            _mover.enabled = false;
            _gravity = _body.gravityScale;
            _held.IsTransported = true;
            _held.StateChanged += HandleHeldState;
            _held.Died += Release;
            _body.gravityScale = 0f;
            _body.linearVelocity = Vector2.zero;
            _body.position = (Vector2)_enemy.transform.position + holdOffset;
            _timer = holdTime;
            _holding = true;
            return true;
        }

        private void Throw()
        {
            Vector2 start = _body.position;
            Vector2 target = storage.transform.position;
            float scale = _gravity > 0f ? _gravity : throwGravity;
            float gravity = -Physics2D.gravity.y * scale;
            float apex = Mathf.Max(start.y, target.y + arcHeight);
            float rise = Mathf.Sqrt(2f * gravity * (apex - start.y));
            float flight = rise / gravity + Mathf.Sqrt(2f * (apex - target.y) / gravity);
            Release();
            _held.IsTransported = true;
            SuspendMover(_held, _mover, _moveEnabled);
            _body.gravityScale = scale;
            _body.linearVelocity = new Vector2((target.x - start.x) / flight, rise);
        }

        private void HandleState(EnemyStateType state)
        {
            if (state == EnemyStateType.Launched || state == EnemyStateType.Possessed)
                Release();
        }

        private void HandleHeldState(EnemyStateType state)
        {
            if (state != EnemyStateType.Empty)
                Release();
        }

        private void Release()
        {
            if (!_holding)
                return;

            _holding = false;
            _held.StateChanged -= HandleHeldState;
            _held.Died -= Release;
            _held.IsTransported = false;
            _mover.enabled = _moveEnabled;
            _body.gravityScale = _gravity;
        }

        private static void SuspendMover(EnemyBase cargo, Behaviour mover, bool moveEnabled)
        {
            mover.enabled = false;
            cargo.StateChanged += Restore;

            void Restore(EnemyStateType state)
            {
                cargo.StateChanged -= Restore;
                cargo.IsTransported = false;
                mover.enabled = moveEnabled;
            }
        }
    }
}
