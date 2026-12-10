using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInputHandler : MonoBehaviour
{
    private PlayerControls _controls;

    public Vector2 MoveInput { get; private set; }
    public bool SprintHeld { get; private set; }

    private void Awake()
    {
        _controls = new PlayerControls();
    }

    private void OnEnable()
    {
        _controls.Gameplay.Enable();

        _controls.Gameplay.Move.performed += OnMove;
        _controls.Gameplay.Move.canceled += OnMove;

        _controls.Gameplay.Sprint.performed += OnSprintStarted;
        _controls.Gameplay.Sprint.canceled += OnSprintCanceled;
    }

    private void OnDisable()
    {
        _controls.Gameplay.Move.performed -= OnMove;
        _controls.Gameplay.Move.canceled -= OnMove;

        _controls.Gameplay.Sprint.performed -= OnSprintStarted;
        _controls.Gameplay.Sprint.canceled -= OnSprintCanceled;

        _controls.Gameplay.Disable();
        ResetInputs();
    }

    private void OnDestroy()
    {
        _controls?.Dispose();
    }

    private void OnMove(InputAction.CallbackContext context)
    {
        MoveInput = context.ReadValue<Vector2>();
    }

    private void OnSprintStarted(InputAction.CallbackContext context)
    {
        SprintHeld = true;
    }

    private void OnSprintCanceled(InputAction.CallbackContext context)
    {
        SprintHeld = false;
    }

    private void ResetInputs()
    {
        MoveInput = Vector2.zero;
        SprintHeld = false;
    }
}