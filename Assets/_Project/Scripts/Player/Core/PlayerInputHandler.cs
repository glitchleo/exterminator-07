using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInputHandler : MonoBehaviour
{
    private PlayerControls _controls;

    // Continuous inputs
    public Vector2 MoveInput { get; private set; }
    public bool SprintHeld { get; private set; }
    public bool JumpHeld { get; private set; }

    // Single-frame & buffered action state
    public bool JumpReleasedThisFrame { get; private set; }
    private float _lastJumpPressedTime = -10f;
    private float _lastDashPressedTime = -10f;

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

        _controls.Gameplay.Jump.started += OnJumpStarted;
        _controls.Gameplay.Jump.canceled += OnJumpCanceled;

        _controls.Gameplay.Dash.started += OnDashStarted;
    }

    private void OnDisable()
    {
        _controls.Gameplay.Move.performed -= OnMove;
        _controls.Gameplay.Move.canceled -= OnMove;

        _controls.Gameplay.Sprint.performed -= OnSprintStarted;
        _controls.Gameplay.Sprint.canceled -= OnSprintCanceled;

        _controls.Gameplay.Jump.started -= OnJumpStarted;
        _controls.Gameplay.Jump.canceled -= OnJumpCanceled;

        _controls.Gameplay.Dash.started -= OnDashStarted;

        _controls.Gameplay.Disable();
        ResetInputs();
    }

    private void OnDestroy()
    {
        _controls?.Dispose();
    }

    private void LateUpdate()
    {
        // Clear single-frame edge flags after all Update() logic has processed them
        JumpReleasedThisFrame = false;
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

    private void OnJumpStarted(InputAction.CallbackContext context)
    {
        JumpHeld = true;
        _lastJumpPressedTime = Time.time;
    }

    private void OnJumpCanceled(InputAction.CallbackContext context)
    {
        JumpHeld = false;
        JumpReleasedThisFrame = true;
    }

    private void OnDashStarted(InputAction.CallbackContext context)
    {
        _lastDashPressedTime = Time.time;
    }

    // --- Buffer Query & Consume API ---

    public bool HasBufferedJump(float bufferWindow)
    {
        return (Time.time - _lastJumpPressedTime) <= bufferWindow;
    }

    public void ConsumeJump()
    {
        _lastJumpPressedTime = -10f;
    }

    public bool HasBufferedDash(float bufferWindow)
    {
        return (Time.time - _lastDashPressedTime) <= bufferWindow;
    }

    public void ConsumeDash()
    {
        _lastDashPressedTime = -10f;
    }

    private void ResetInputs()
    {
        MoveInput = Vector2.zero;
        SprintHeld = false;
        JumpHeld = false;
        JumpReleasedThisFrame = false;
        ConsumeJump();
        ConsumeDash();
    }
}