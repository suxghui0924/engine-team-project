using DevLib.HashDataSystem;
using UnityEngine;
using DevLib.ModuleSystem;

namespace WorkFolder.SUH._Scripts.Agent
{
    public sealed class AgentAnimator : MonoModule, IAfterInitModule
    {
        [SerializeField] private HashDataSO _speedHash;

        private Animator _animator;

        public void AfterInit()
        {
            _animator = Owner.GetComponentInChildren<Animator>();
        }

        public void SetSpeed(float speed)
        {
            if (_speedHash == null)
                return;
            _animator.SetFloat(_speedHash.HashValue, Mathf.Abs(speed));
        }
    }
}
