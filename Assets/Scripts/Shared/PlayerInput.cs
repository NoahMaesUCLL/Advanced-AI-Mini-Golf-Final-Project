using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInput : MonoBehaviour
{
    private InputSystem_Actions inputActions;

    public event Action OnShootReleased;

    private void Awake() {
        inputActions = new InputSystem_Actions();
    }

    private void OnEnable() {
        inputActions.Player.Enable();

        inputActions.Player.Shoot.canceled += ShootCanceled;
    }

    private void OnDisable() {
        inputActions.Player.Shoot.canceled -= ShootCanceled;

        inputActions.Player.Disable();
    }

    private void ShootCanceled(InputAction.CallbackContext context) {
        OnShootReleased?.Invoke();
    }

    public float GetOrientation() {
        return inputActions.Player.Orientation.ReadValue<float>();
    }

    public bool IsShootHeld() {
        return inputActions.Player.Shoot.ReadValue<float>() > 0f;
    }
}