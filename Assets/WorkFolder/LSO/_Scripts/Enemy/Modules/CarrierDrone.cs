using DevLib.ModuleSystem;
using UnityEngine;
using WorkFolder.LSO._Scripts.Enemy.Data;
using EnemyBase = WorkFolder.LSO._Scripts.Enemy.Enemy;

namespace WorkFolder.LSO._Scripts.Enemy.Modules
{
    public sealed class CarrierDrone : MonoModule, IAfterInitModule
    {
        [SerializeField] private EnemyBase cargo;
        [SerializeField] private float carryRange = 2f;
        [SerializeField] private float carrySpeed = 1.3f;
        [SerializeField] private Vector2 hangOffset = new(0f, -1.2f);

        private EnemyBase _enemy;
        private Rigidbody2D _body;
        private Rigidbody2D _cargoBody;
        private float _gravity;
        private float _timer;
        private bool _attached;
        private bool _resetHang;

        private void Start()
        {
            _cargoBody = cargo.GetComponent<Rigidbody2D>();
            _gravity = _cargoBody.gravityScale;
            cargo.StateChanged += HandleCargoState;
            cargo.Died += Release;
            _resetHang = true;
        }

        private void FixedUpdate()
        {
            if (_enemy.State == EnemyStateType.Launched || _enemy.IsPossessed)
                return;

            _timer += Time.fixedDeltaTime;
            _body.gravityScale = 0f;
            _body.linearVelocity = Vector2.zero;
            _body.position = _enemy.HomePos + Vector2.up * (Mathf.Sin(_timer * carrySpeed) * carryRange);
            if (_resetHang)
            {
                _resetHang = false;
                _attached = cargo.gameObject.activeInHierarchy && !cargo.IsPossessed &&
                    cargo.State != EnemyStateType.Launched;
            }

            if (!_attached)
                return;

            cargo.IsTransported = true;
            _cargoBody.position = _body.position + hangOffset;
            _cargoBody.linearVelocity = Vector2.zero;
            _cargoBody.gravityScale = 0f;
        }

        private void OnDisable() => Release();

        private void OnDestroy()
        {
            _enemy.StateChanged -= HandleState;
            _enemy.Respawned -= HandleRespawned;
            cargo.StateChanged -= HandleCargoState;
            cargo.Died -= Release;
        }

        public void AfterInit()
        {
            _enemy = (EnemyBase)Owner;
            _body = _enemy.GetComponent<Rigidbody2D>();
            _enemy.StateChanged += HandleState;
            _enemy.Respawned += HandleRespawned;
        }

        private void HandleState(EnemyStateType state)
        {
            if (state == EnemyStateType.Launched || state == EnemyStateType.Possessed)
                Release();
        }

        private void HandleCargoState(EnemyStateType state)
        {
            if (state == EnemyStateType.Possessed || state == EnemyStateType.Launched)
                Release();
        }

        private void Release()
        {
            if (!_attached)
                return;

            _attached = false;
            cargo.IsTransported = false;
            _cargoBody.gravityScale = _gravity;
        }

        private void HandleRespawned()
        {
            Release();
            _timer = 0f;
            _resetHang = true;
        }
    }
}
