using UnityEngine;
using UnityEngine.InputSystem;

namespace DevLib.InputSO
{
    [CreateAssetMenu(fileName = "Input Data", menuName = "SO/Player Input SO", order = 0)]
    public class InputSO : ScriptableObject, Controls.IPlayerActions
    {
        public event System.Action OnKeyPressJump;
        public event System.Action OnKeyReleaseJump;
        public event System.Action OnKeyPressDash;
        public event System.Action OnKeyPressSkill;
        public event System.Action OnKeyPressPossessionEnter;
        public event System.Action OnKeyPressMiniMap;
        public event System.Action OnKeyPressPause;

        public event System.Action OnCamLook;

        private Controls _controls;

        public Vector2 MovementInput { get; private set; }
        public Vector2 AimInput { get; private set; }
        public Vector2 PointInput { get; private set; }
        public float CameraLookInput { get; private set; }


        private void OnEnable()
        {
            if (_controls == null)
            {
                _controls = new Controls();
                _controls.Player.SetCallbacks(this);
            }

            _controls.Player.Enable();
        }

        private void OnDisable()
        {
            if (_controls != null)
                _controls.Player.Disable();
        }

        public void OnMove(InputAction.CallbackContext context)
        {
            MovementInput = context.ReadValue<Vector2>();
        }

     

        public void OnDash(InputAction.CallbackContext context)
        {
            if(context.performed)
                OnKeyPressDash?.Invoke();
        }

        public void OnJump(InputAction.CallbackContext context)
        {
            if(context.performed)
                OnKeyPressJump?.Invoke();
            if(context.canceled)
                OnKeyReleaseJump?.Invoke();
        }

        public void OnSkill(InputAction.CallbackContext context)
        {
            if(context.performed)
                OnKeyPressSkill?.Invoke();
        }

        public void OnPossessionEnter(InputAction.CallbackContext context)
        {
            if(context.performed)
                OnKeyPressPossessionEnter?.Invoke();
        }

        public void OnAimPoint(InputAction.CallbackContext context)
        {
            PointInput = context.ReadValue<Vector2>();
        }

        public void OnAimStick(InputAction.CallbackContext context)
        {
            AimInput = context.ReadValue<Vector2>();
        }

        public void OnMiniMap(InputAction.CallbackContext context)
        {
            if(context.performed)
                OnKeyPressMiniMap?.Invoke();
        }

        public void OnPause(InputAction.CallbackContext context)
        {
            if(context.performed)
                OnKeyPressPause?.Invoke();
        }

        public void OnCameraLook(InputAction.CallbackContext context)
        {
            CameraLookInput = context.ReadValue<float>();

            if (context.performed)
                OnCamLook?.Invoke();
        }
    }
}
