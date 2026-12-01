using System;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace WorkFolder.SUH._Scripts.Boot
{
    public sealed class BootNavWake : IDisposable
    {
        private readonly InputAction _action;
        private readonly Selectable _first;

        public BootNavWake(Selectable first)
        {
            _first = first;
            _action = new InputAction("BootNavWake", InputActionType.Button);
            _action.AddBinding("<Keyboard>/upArrow");
            _action.AddBinding("<Keyboard>/downArrow");
            _action.AddBinding("<Keyboard>/leftArrow");
            _action.AddBinding("<Keyboard>/rightArrow");
            _action.AddBinding("<Gamepad>/dpad/up");
            _action.AddBinding("<Gamepad>/dpad/down");
            _action.performed += HandlePerformed;
            _action.Enable();
        }

        public void Dispose()
        {
            _action.performed -= HandlePerformed;
            _action.Disable();
            _action.Dispose();
        }

        private void HandlePerformed(InputAction.CallbackContext _)
        {
            if (EventSystem.current.currentSelectedGameObject == null)
                _first.Select();
        }
    }
}
