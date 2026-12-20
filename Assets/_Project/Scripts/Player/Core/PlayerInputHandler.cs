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
    private float _lastAttackPressedTime = -10f;
    private float _lastSwapWeaponPressedTime = -10f;
    private float _lastParryPressedTime = -10f;
    private float _lastConvertPressedTime = -10f;
    private float _lastRepairPressedTime = -10f;
    private float _lastInteractPressedTime = -10f;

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

        _controls.Gameplay.Attack.started += OnAttackStarted;

        _controls.Gameplay.SwapWeapon.started += OnSwapWeaponStarted;

        _controls.Gameplay.Parry.started += OnParryStarted;

        _controls.Gameplay.ConvertEnergy.started += OnConvertEnergyStarted;

        _controls.Gameplay.Repair.started += OnRepairStarted;

        _controls.Gameplay.Interact.started +=OnInteractStarted;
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

        _controls.Gameplay.Attack.started -= OnAttackStarted;

        _controls.Gameplay.SwapWeapon.started -= OnSwapWeaponStarted;

        _controls.Gameplay.Parry.started -= OnParryStarted;

        _controls.Gameplay.ConvertEnergy.started -= OnConvertEnergyStarted;

        _controls.Gameplay.Repair.started -= OnRepairStarted;

        _controls.Gameplay.Interact.started -= OnInteractStarted;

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
    private void OnAttackStarted(InputAction.CallbackContext context)
    {
        _lastAttackPressedTime = Time.time;
    }
    private void OnSwapWeaponStarted(InputAction.CallbackContext context)
    {
        _lastSwapWeaponPressedTime = Time.time;
    }
    private void OnParryStarted(InputAction.CallbackContext context)
    {
        _lastParryPressedTime = Time.time;
    }
    private void OnConvertEnergyStarted(InputAction.CallbackContext context)
    {
        _lastConvertPressedTime = Time.time;
    }
    private void OnRepairStarted(InputAction.CallbackContext context)
    {
        _lastRepairPressedTime = Time.time;
    }
    private void OnInteractStarted(InputAction.CallbackContext context)
    {
        _lastInteractPressedTime = Time.time;
    }

    // --- Buffer Query & Consume API ---

    public bool HasBufferedJump(float bufferWindow) => (Time.time - _lastJumpPressedTime) <= bufferWindow;  
    public void ConsumeJump() => _lastJumpPressedTime = -10f;

    public bool HasBufferedDash(float bufferWindow) => (Time.time - _lastDashPressedTime) <= bufferWindow;
    public void ConsumeDash() => _lastDashPressedTime = -10f;
    
    public bool HasBufferedAttack(float bufferWindow) => (Time.time - _lastAttackPressedTime) <= bufferWindow;
    public void ConsumeAttack() => _lastAttackPressedTime = -10f;

    public bool HasBufferedSwapWeapon(float bufferWindow) => (Time.time - _lastSwapWeaponPressedTime) <= bufferWindow;
    public void ConsumeSwapWeapon() => _lastSwapWeaponPressedTime = -10f;

    public bool HasBufferedParry(float bufferWindow) => (Time.time - _lastParryPressedTime) <= bufferWindow;
    public void ConsumeParry() => _lastParryPressedTime = -10f;

    public bool HasBufferedConvertEnergy(float bufferWindow) => (Time.time - _lastConvertPressedTime) <= bufferWindow;
    public void ConsumeConvertEnergy() => _lastConvertPressedTime = -10f;

    public bool HasBufferedRepair(float bufferWindow) => (Time.time - _lastRepairPressedTime) <= bufferWindow;
    public void ConsumeRepair() => _lastRepairPressedTime = -10f;

    public bool HasBufferedInteract(float bufferWindow) => (Time.time - _lastInteractPressedTime) <= bufferWindow;
    public void ConsumeInteract() => _lastInteractPressedTime = -10f;

    private void ResetInputs()
    {
        MoveInput = Vector2.zero;
        SprintHeld = false;
        JumpHeld = false;
        JumpReleasedThisFrame = false;
        ConsumeJump();
        ConsumeDash();
        ConsumeAttack();
        ConsumeSwapWeapon();
        ConsumeParry();
        ConsumeConvertEnergy();
        ConsumeRepair();
        ConsumeInteract();
    }
}