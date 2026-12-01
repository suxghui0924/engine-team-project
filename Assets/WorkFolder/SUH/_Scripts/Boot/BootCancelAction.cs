using System;
using UnityEngine.InputSystem;

namespace WorkFolder.SUH._Scripts.Boot
{
    public sealed class BootCancelAction : IDisposable
    {
        private readonly InputAction _action;
        private readonly System.Action _onCancel;

        public BootCancelAction(System.Action onCancel)
        {
            _onCancel = onCancel;
            _action = new InputAction("BootCancel", InputActionType.Button);
            _action.AddBinding("<Keyboard>/escape");
            _action.AddBinding("<Gamepad>/buttonEast");
            _action.performed += HandlePerformed;
            _action.Enable();
        }

        public void Dispose()
        {
            _action.performed -= HandlePerformed;
            _action.Disable();
            _action.Dispose();
        }

        private void HandlePerformed(InputAction.CallbackContext _) => _onCancel.Invoke();
    }
}
