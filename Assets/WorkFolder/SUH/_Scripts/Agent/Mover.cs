using DevLib.ModuleSystem;
using UnityEngine;
using WorkFolder.SUH._Scripts.Agent.Interface;

namespace WorkFolder.SUH._Scripts.Agent
{
    public sealed class Mover : MonoModule, IMover, IAfterInitModule
    {
        [SerializeField] private float _moveSpeed = 8.3f;

        private Rigidbody2D _rigidbody;

        public Vector2 Velocity => _rigidbody.linearVelocity;

        public void ConfigureSpeed(float speed)
        {
            _moveSpeed = Mathf.Max(0f, speed);
        }

        public void AfterInit()
        {
            _rigidbody = Owner.GetComponent<Rigidbody2D>();
        }

        public void MoveRigidbody(float direction)
        {
            Vector2 velocity = _rigidbody.linearVelocity;
            // 아날로그 입력도 -1, 0, 1 로 잘라 바로 최고 속도로 움직인다
            float targetDir = Mathf.Abs(direction) > 0.2f ? Mathf.Sign(direction) : 0f;
            velocity.x = targetDir * _moveSpeed;
            _rigidbody.linearVelocity = velocity;
        }

        public void StopImplement()
        {
            MoveRigidbody(0f);
        }
    }
}
