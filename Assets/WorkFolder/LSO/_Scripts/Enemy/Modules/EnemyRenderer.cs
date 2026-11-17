using Agents;
using DevLib.ModuleSystem;
using UnityEngine;
using WorkFolder.LSO._Scripts.Enemy.Interfaces;

namespace WorkFolder.LSO._Scripts.Enemy.Modules
{
    public sealed class EnemyRenderer : MonoModule, IEnemyRenderer
    {
        private static readonly Quaternion FlipRotation = Quaternion.Euler(0f, 180f, 0f);

        [SerializeField] private Animator _animator;
        [SerializeField] private float _flipThreshold = 0.3f;

        private Vector2 _facingDir = Vector2.right;

        public event System.Action OnAnimationEnd;
        public event System.Action OnDamageCast;
        public event System.Action OnHeavyCast;
        public event System.Action OnFootstep;

        public Animator Animator => _animator;
        public Vector2 FacingDirection => _facingDir;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _facingDir = _animator.transform.localRotation.eulerAngles.y > 90f ? Vector2.left : Vector2.right;
        }

        public void SetMovementDirection(Vector2 direction)
        {
            if (Mathf.Abs(direction.x) < _flipThreshold)
                return;

            _facingDir = direction.x > 0f ? Vector2.right : Vector2.left;
            _animator.transform.localRotation = direction.x > 0f ? Quaternion.identity : FlipRotation;
        }

        public void RenderClip(int clipHash) => _animator.Play(clipHash, 0, 0f);

        public void RenderClipIfNotPlaying(int clipHash)
        {
            AnimatorStateInfo clip = _animator.GetCurrentAnimatorStateInfo(0);
            if (clip.shortNameHash == clipHash || clip.fullPathHash == clipHash)
                return;

            RenderClip(clipHash);
        }

        public void AnimEvent_End() => OnAnimationEnd?.Invoke();

        public void AnimEvent_DamageCast() => OnDamageCast?.Invoke();

        public void AnimEvent_HeavyCast() => OnHeavyCast?.Invoke();

        public void AnimEvent_Footstep() => OnFootstep?.Invoke();
    }
}
