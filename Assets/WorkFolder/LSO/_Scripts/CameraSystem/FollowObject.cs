using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using UnityEngine;

namespace WorkFolder.LSO._Scripts.CameraSystem
{
    public sealed class FollowObject : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private float smoothTime = 0.15f;
        [SerializeField] private float leadResponse = 8f;
        [SerializeField] private float switchDuration = 0.5f;
        [SerializeField] private float teleportDistance = 3f;
        [SerializeField] private float focusSmoothTime = 0.2f;
        [SerializeField] private float focusEnterTime = 0.5f;
        [SerializeField] private float focusHoldTime = 2f;
        [SerializeField] private float focusExitTime = 0.5f;

        private CancellationToken _destroyToken;
        private CancellationTokenSource _focusSource;
        private Transform _focusTarget;
        private Tween _tween;
        private Tween _focusTween;
        private Vector3 _velocity;
        private Vector3 _switchStart;
        private Vector3 _lead;
        private Vector3 _lastTargetPos;
        private Vector3 _focusPosition;
        private Vector3 _focusGoalPos;
        private Vector3 _focusPosVelocity;
        private float _blend;
        private float _focusWeight;
        private float _focusGoal;
        private float _focusVelocity;
        private bool _switching;
        private bool _cinematicActive;
        private bool _focusReleased;

        public Transform Target => target;

        private void Awake()
        {
            _destroyToken = this.GetCancellationTokenOnDestroy();
            _lastTargetPos = target.position;
        }

        private void LateUpdate()
        {
            Vector3 targetPos = target.position;
            if ((targetPos - _lastTargetPos).sqrMagnitude > teleportDistance * teleportDistance)
            {
                SnapToTarget();
                return;
            }

            float dt = Time.deltaTime;
            if (dt > 0f)
            {
                Vector3 targetVelocity = (targetPos - _lastTargetPos) / dt;
                _lead = Vector3.Lerp(_lead, targetVelocity, leadResponse * dt);
            }
            _lastTargetPos = targetPos;

            if (_switching)
            {
                Vector3 switchGoal = targetPos;
                switchGoal.z = transform.position.z;
                transform.position = Vector3.Lerp(_switchStart, switchGoal, _blend);
                return;
            }

           
            Vector3 goal = targetPos + _lead * smoothTime;
            if (_cinematicActive)
            {
                _focusPosition = _focusTarget.position;
            }
            else
            {
                _focusWeight = Mathf.SmoothDamp(_focusWeight, _focusGoal, ref _focusVelocity, focusSmoothTime);
                _focusPosition = Vector3.SmoothDamp(_focusPosition, _focusGoalPos,
                    ref _focusPosVelocity, focusSmoothTime);
            }

            if (_focusWeight > 0f)
                goal = Vector3.Lerp(goal, _focusPosition, _focusWeight);

            goal.z = transform.position.z;
            transform.position = Vector3.SmoothDamp(transform.position, goal, ref _velocity, smoothTime);
        }

        private void OnDestroy()
        {
            _tween?.Kill();
            _focusTween?.Kill();
        }

        public void SetTarget(Transform target)
        {
            _tween?.Kill();
            _switching = false;
            this.target = target;
            _velocity = Vector3.zero;
            ResetLead();
        }

        
        public void SnapToTarget()
        {
            _tween?.Kill();
            _switching = false;
            CancelCinematic();
            _focusGoal = 0f;
            _focusWeight = 0f;
            _focusVelocity = 0f;
            _focusPosVelocity = Vector3.zero;
            if (target.TryGetComponent(out CamTargetDriver driver))
                driver.Snap();

            Vector3 goal = target.position;
            goal.z = transform.position.z;
            transform.position = goal;
            _velocity = Vector3.zero;
            ResetLead();
        }

        public UniTask SwitchTarget(Transform target) => SwitchTarget(target, switchDuration);

        public void SetFocus(Vector3 focusPosition, float weight)
        {
            if (_cinematicActive)
                return;

            _focusGoalPos = focusPosition;
            _focusGoal = weight;

            if (_focusWeight > 0f)
                return;

            _focusPosition = focusPosition;
            _focusPosVelocity = Vector3.zero;
        }

        public void ClearFocus()
        {
            if (_cinematicActive)
                return;

            _focusGoal = 0f;
        }

        public UniTask FocusOn(Transform focusTarget, float weight = 1f)
            => FocusOn(focusTarget, focusEnterTime, focusHoldTime, focusExitTime, weight);

        public UniTask FocusOn(Transform focusTarget, float enterTime, float holdTime,
            float exitTime, float weight = 1f)
            => RunFocus(focusTarget, enterTime, holdTime, exitTime, weight, false);

        public UniTask FocusUntilReleased(Transform focusTarget, float weight = 1f)
            => FocusUntilReleased(focusTarget, focusEnterTime, focusExitTime, weight);

        public UniTask FocusUntilReleased(Transform focusTarget, float enterTime,
            float exitTime, float weight = 1f)
            => RunFocus(focusTarget, enterTime, 0f, exitTime, weight, true);

        public UniTask ReleaseFocus()
        {
            if (!_cinematicActive)
                return UniTask.CompletedTask;

            _focusReleased = true;
            CancellationTokenSource focusSource = _focusSource;
            return UniTask.WaitWhile(() => _cinematicActive && ReferenceEquals(_focusSource, focusSource),
                PlayerLoopTiming.LastPostLateUpdate, focusSource.Token);
        }

        public async UniTask SwitchTarget(Transform target, float duration)
        {
            _tween?.Kill();
            this.target = target;
            _switchStart = transform.position;
            _blend = 0f;
            _switching = true;
            ResetLead();

            _tween = DOTween.To(() => _blend, value => _blend = value, 1f, duration).SetEase(Ease.InOutSine);
            await UniTask.WaitWhile(() => _tween.IsActive(), cancellationToken: _destroyToken);

            _velocity = Vector3.zero;
            _switching = false;
        }

        private async UniTask RunFocus(Transform focusTarget, float enterTime, float holdTime,
            float exitTime, float weight, bool waitForRelease)
        {
            CancelCinematic();
            CancellationTokenSource focusSource = CancellationTokenSource.CreateLinkedTokenSource(_destroyToken);
            CancellationToken focusToken = focusSource.Token;
            _focusSource = focusSource;
            _focusTarget = focusTarget;
            _cinematicActive = true;
            _focusReleased = false;

            try
            {
                await TweenFocus(Mathf.Clamp01(weight), enterTime, focusToken);
                float deadline = Time.time + Mathf.Max(0f, holdTime);
                await UniTask.WaitUntil(() => _focusReleased || (!waitForRelease && Time.time >= deadline),
                    PlayerLoopTiming.LastPostLateUpdate, focusToken);
                await TweenFocus(0f, exitTime, focusToken);
                focusToken.ThrowIfCancellationRequested();
            }
            finally
            {
                FinishCinematic(focusSource);
            }
        }

        private async UniTask TweenFocus(float weight, float duration, CancellationToken focusToken)
        {
            _focusTween?.Kill();
            _focusTween = DOTween.To(() => _focusWeight, value => _focusWeight = value,
                weight, Mathf.Max(0f, duration)).SetEase(Ease.InOutSine);
            await UniTask.WaitWhile(() => _focusTween.IsActive(),
                PlayerLoopTiming.LastPostLateUpdate, focusToken);
        }

        private void CancelCinematic()
        {
            if (!_cinematicActive)
                return;

            _cinematicActive = false;
            _focusTween?.Kill();
            _focusSource.Cancel();
        }

        private void FinishCinematic(CancellationTokenSource focusSource)
        {
            if (_cinematicActive && ReferenceEquals(_focusSource, focusSource))
            {
                _cinematicActive = false;
                _focusGoal = 0f;
                _focusWeight = 0f;
            }
            focusSource.Dispose();
        }

        private void ResetLead()
        {
            _lead = Vector3.zero;
            _lastTargetPos = target.position;
        }
    }
}
