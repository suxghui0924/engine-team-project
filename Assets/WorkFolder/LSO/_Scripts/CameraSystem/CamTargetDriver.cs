using DevLib.InputSO;
using UnityEngine;

namespace WorkFolder.LSO._Scripts.CameraSystem
{
    public sealed class CamTargetDriver : MonoBehaviour
    {
        [SerializeField] private CameraFeelSO feel;
        [SerializeField] private InputSO input;

        private ICameraState _state;
        private Transform _owner;
        private float _velocityX;
        private float _velocityY;
        private float _anchorY;
        private float _height;
        private bool _snapped;
        private float _lookTime;
        private float _lookDirection;

        private void Awake()
        {
            _state = GetComponentInParent<ICameraState>();
            _owner = ((Component)_state).transform;
        }

        private void Update() => Tick();

        private void OnDisable()
        {
            _lookTime = 0f;
            _lookDirection = 0f;
            _snapped = false;
        }
        
        public void Snap()
        {
            _snapped = false;
            Tick();
        }

        private void Tick()
        {
            float goalX = _state.IsFacingRight ? feel.horizontalOffset : -feel.horizontalOffset;
            float goalY = _owner.position.y + GetAnchorOffset(out bool falling) + GetLookOffset();
            float smoothTime = falling ? feel.fallSmoothTime : feel.verticalSmoothTime;

            Vector3 position = transform.localPosition;
            if (_snapped)
            {
                position.x = Mathf.SmoothDamp(position.x, goalX, ref _velocityX, feel.horizontalSmoothTime);
                _height = Mathf.SmoothDamp(_height, goalY, ref _velocityY, smoothTime);
            }
            else
            {
                position.x = goalX;
                _height = goalY;
                _velocityX = 0f;
                _velocityY = 0f;
                _snapped = true;
            }

            position.y = _height - _owner.position.y;
            transform.localPosition = position;
        }

        private float GetAnchorOffset(out bool falling)
        {
            float ownerY = _owner.position.y;
            if (!_snapped || _state.IsStable)
                _anchorY = ownerY;

            falling = _anchorY > ownerY + feel.fallLeash;
            _anchorY = Mathf.Clamp(_anchorY, ownerY - feel.riseLeash, ownerY + feel.fallLeash);
            return _anchorY - ownerY;
        }

        private float GetLookOffset()
        {
            float look = input.CameraLookInput;
            if (Mathf.Abs(look) < 0.01f)
            {
                _lookTime = 0f;
                _lookDirection = 0f;
                return 0f;
            }

            float direction = Mathf.Sign(look);
            if (direction != _lookDirection)
            {
                _lookTime = 0f;
                _lookDirection = direction;
            }

            _lookTime += Time.deltaTime;
            if (_lookTime < feel.lookDelay)
                return 0f;

            return direction > 0f ? feel.lookUpOffset : feel.lookDownOffset;
        }
    }
}
