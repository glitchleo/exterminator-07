using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(PlayerInputHandler), typeof(PlayerSensors))]
public class PlayerController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerMovementStats _stats;
    [SerializeField] private Transform _visualsTransform;

    public PlayerMovementStats Stats => _stats;
    public PlayerInputHandler Input { get; private set; }
    public PlayerSensors Sensors { get; private set; }
    public Rigidbody2D Rb { get; private set; }

    // State Machine & States
    public PlayerStateMachine StateMachine { get; private set; }
    public PlayerIdleState IdleState { get; private set; }
    public PlayerMoveState MoveState { get; private set; }
    public PlayerJumpState JumpState { get; private set; }
    public PlayerInAirState InAirState { get; private set; }
    public PlayerWallSlideState WallSlideState { get; private set; }
    public PlayerWallJumpState WallJumpState { get; private set; }
    public PlayerDashState DashState { get; private set; }
    public PlayerActionState ActionState { get; private set; }

    // Shared Movement State
    public int FacingDirection { get; private set; } = 1; // 1 = Right, -1 = Left
    public Vector2 CurrentVelocity => Rb.linearVelocity;

    public int RemainingAirJumps { get; private set; }
    public bool CanAirJump => RemainingAirJumps > 0;

    public float CoyoteTimer { get; private set; }
    public bool CanCoyoteJump => CoyoteTimer > 0f;

    // Wall Slide & Wall Jump State
    public int LastWallDirection { get; private set; }
    public float WallCoyoteTimer { get; private set; }
    public float WallJumpLockTimer { get; private set; }
    public bool IsWallJumpLocked => WallJumpLockTimer > 0f;
    public bool CanWallJump => !IsWallJumpLocked && (Sensors.IsTouchingWall || WallCoyoteTimer > 0f);
    public int EffectiveWallDirection => Sensors.WallDirection != 0 ? Sensors.WallDirection : LastWallDirection;

    // Dash State
    public int RemainingAirDashes { get; private set; }
    public float DashCooldownTimer { get; private set; }
    public bool CanDash => DashCooldownTimer <= 0f && (Sensors.IsGrounded || RemainingAirDashes > 0);

    private void Awake()
    {
        Rb = GetComponent<Rigidbody2D>();
        Input = GetComponent<PlayerInputHandler>();
        Sensors = GetComponent<PlayerSensors>();

        // Disable built-in Rigidbody2D gravity; PlayerAirborneState integrates analytical gravity
        Rb.gravityScale = 0f;

        StateMachine = new PlayerStateMachine();
        IdleState = new PlayerIdleState(this, StateMachine);
        MoveState = new PlayerMoveState(this, StateMachine);
        JumpState = new PlayerJumpState(this, StateMachine);
        InAirState = new PlayerInAirState(this, StateMachine);
        WallSlideState = new PlayerWallSlideState(this, StateMachine);
        WallJumpState = new PlayerWallJumpState(this, StateMachine);
        DashState = new PlayerDashState(this, StateMachine);
        ActionState = new PlayerActionState(this, StateMachine);
    }

    private void Start()
    {
        StateMachine.Initialize(IdleState);
    }

    private void Update()
    {
        TickDashCooldown(Time.deltaTime);
        StateMachine.CurrentState.LogicUpdate();
    }

    private void FixedUpdate()
    {
        Sensors.CheckAllSensors();
        StateMachine.CurrentState.PhysicsUpdate();
    }

    // --- Velocity Helpers ---

    public void SetVelocity(Vector2 velocity)
    {
        Rb.linearVelocity = velocity;
    }

    public void SetVelocityX(float velocityX)
    {
        Rb.linearVelocity = new Vector2(velocityX, Rb.linearVelocity.y);
    }

    public void SetVelocityY(float velocityY)
    {
        Rb.linearVelocity = new Vector2(Rb.linearVelocity.x, velocityY);
    }

    // --- Jump & Coyote Helpers ---

    public void ResetAirJumps() => RemainingAirJumps = Stats.MaxAirJumps;
    public void UseAirJump() => RemainingAirJumps = Mathf.Max(0, RemainingAirJumps - 1);

    public void ResetCoyoteTimer() => CoyoteTimer = Stats.CoyoteTime;
    public void ConsumeCoyoteTime() => CoyoteTimer = 0f;
    public void TickCoyoteTimer(float deltaTime) => CoyoteTimer = Mathf.Max(0f, CoyoteTimer - deltaTime);

    // --- Wall Jump & Wall Coyote Helpers ---

    public void SetLastWallDirection(int wallDirection) => LastWallDirection = wallDirection;
    public void ResetWallCoyoteTimer() => WallCoyoteTimer = Stats.WallCoyoteTime;
    public void ConsumeWallCoyoteTime() => WallCoyoteTimer = 0f;
    public void TickWallCoyoteTimer(float deltaTime) => WallCoyoteTimer = Mathf.Max(0f, WallCoyoteTimer - deltaTime);

    public void StartWallJumpLock() => WallJumpLockTimer = Stats.WallJumpLockTime;
    public void ClearWallJumpLock() => WallJumpLockTimer = 0f;
    public void TickWallJumpLockTimer(float deltaTime) => WallJumpLockTimer = Mathf.Max(0f, WallJumpLockTimer - deltaTime);

    // --- Dash Helpers ---

    public void ResetAirDashes() => RemainingAirDashes = Stats.MaxAirDashes;
    public void UseAirDash() => RemainingAirDashes = Mathf.Max(0, RemainingAirDashes - 1);
    public void StartDashCooldown() => DashCooldownTimer = Stats.DashCooldown;
    private void TickDashCooldown(float deltaTime) => DashCooldownTimer = Mathf.Max(0f, DashCooldownTimer - deltaTime);

    // --- Facing Direction ---

    public void CheckIfShouldFlip(float xInput)
    {
        if (xInput > 0.01f && FacingDirection != 1)
        {
            Flip(1);
        }
        else if (xInput < -0.01f && FacingDirection != -1)
        {
            Flip(-1);
        }
    }

    public void ForceFlip(int direction)
    {
        if (direction != 0 && FacingDirection != direction)
        {
            Flip(direction);
        }
    }

    private void Flip(int newDirection)
    {
        FacingDirection = newDirection;
        if (_visualsTransform != null)
        {
            _visualsTransform.localScale = new Vector3(FacingDirection, _visualsTransform.localScale.y, 1f);
        }
    }
}