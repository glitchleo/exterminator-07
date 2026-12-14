using UnityEngine;

[CreateAssetMenu(fileName = "NewMovementStats", menuName = "Player/Movement Stats")]
public class PlayerMovementStats : ScriptableObject
{
    [Header("Horizontal Movement")]
    public float WalkSpeed = 8f;
    public float SprintSpeed = 13f;
    public float GroundAcceleration = 70f;
    public float GroundDeceleration = 85f;

    [Header("Air Control")]
    public float AirAcceleration = 55f;
    public float AirDeceleration = 45f;

    [Header("Jump Kinematics (Designer Targets)")]
    [Tooltip("Exact apex height of a full primary jump in Unity units (1 unit = 1 tile).")]
    public float JumpHeight = 4.2f;
    [Tooltip("Seconds from takeoff until vertical velocity reaches zero at the apex.")]
    public float TimeToJumpApex = 0.38f;

    [Header("Variable Jump & Gravity Shaping")]
    [Range(0.1f, 1f)]
    [Tooltip("Multiplier applied to upward velocity when the jump button is released early.")]
    public float JumpCutMultiplier = 0.5f;
    [Tooltip("Gravity multiplier while falling (vy < 0) for a snappy descent.")]
    public float FallGravityMultiplier = 1.65f;
    [Tooltip("Vertical speed threshold near the peak where apex hang gravity applies.")]
    public float ApexHangThreshold = 1.5f;
    [Range(0.1f, 1f)]
    [Tooltip("Gravity multiplier near the jump peak for extra mid-air precision.")]
    public float ApexGravityMultiplier = 0.55f;
    [Tooltip("Maximum downward falling speed (terminal velocity).")]
    public float MaxFallSpeed = 22f;

    [Header("Double Jump & Forgiveness Windows")]
    [Tooltip("Number of extra jumps allowed in mid-air (1 = Double Jump).")]
    public int MaxAirJumps = 1;
    [Range(0.3f, 1.2f)]
    [Tooltip("Height ratio of an air jump relative to a primary jump.")]
    public float AirJumpHeightMultiplier = 0.85f;
    [Tooltip("Grace period (seconds) after walking off a ledge where a ground jump is still allowed.")]
    public float CoyoteTime = 0.12f;
    [Tooltip("Pre-landing window (seconds) that buffers an early jump press.")]
    public float JumpBufferTime = 0.12f;

    [Header("Wall Slide & Wall Jump")]
    [Tooltip("Maximum downward speed while sliding down a wall.")]
    public float WallSlideSpeed = 3.5f;
    [Tooltip("Faster downward slide speed when holding Down while on a wall.")]
    public float WallFastSlideSpeed = 9f;
    [Tooltip("Deceleration rate when latching onto a wall at high fall speed.")]
    public float WallSlideAcceleration = 50f;
    [Tooltip("Diagonal launch velocity applied on wall jump (X = away from wall, Y = upward).")]
    public Vector2 WallJumpVelocity = new Vector2(11f, 18.5f);
    [Tooltip("Duration (seconds) horizontal air input is locked after kicking off a wall.")]
    public float WallJumpLockTime = 0.14f;
    [Tooltip("Grace period (seconds) after detaching from a wall where a wall jump is still allowed.")]
    public float WallCoyoteTime = 0.12f;
    [Tooltip("If enabled, latching onto a wall refreshes mid-air double jumps.")]
    public bool ResetAirJumpsOnWallSlide = true;
    [Tooltip("If enabled, releasing Jump early cuts upward wall-jump velocity.")]
    public bool AllowWallJumpCut = true;

    [Header("Dash Kinematics & Controls")]
    [Tooltip("Exact horizontal distance covered by a full unobstructed dash in Unity units.")]
    public float DashDistance = 5.5f;
    [Tooltip("Duration of the dash burst in seconds.")]
    public float DashDuration = 0.16f;
    [Tooltip("Minimum cooldown (seconds) between consecutive dashes.")]
    public float DashCooldown = 0.45f;
    [Tooltip("Number of dashes allowed while airborne before touching ground (1 = standard air dash).")]
    public int MaxAirDashes = 1;
    [Range(0.1f, 1f)]
    [Tooltip("Horizontal velocity multiplier applied when exiting a dash to prevent overshooting platforms.")]
    public float DashEndHorizontalMultiplier = 0.65f;
    [Tooltip("Input buffer window (seconds) for Dash presses.")]
    public float DashBufferTime = 0.12f;
    [Tooltip("If enabled, latching onto a wall refreshes air dashes in addition to air jumps.")]
    public bool ResetAirDashesOnWallSlide = false;
    [Tooltip("If enabled, pressing Jump during a grounded/coyote dash cancels into a momentum jump.")]
    public bool AllowDashJumpCancel = true;

    // Derived kinematic values (computed automatically — do not hand-edit)
    public float Gravity { get; private set; }
    public float InitialJumpVelocity { get; private set; }
    public float InitialAirJumpVelocity { get; private set; }
    public float DashSpeed { get; private set; }

    private void OnEnable()
    {
        RecalculateJumpPhysics();
    }

    private void OnValidate()
    {
        RecalculateJumpPhysics();
    }

    public void RecalculateJumpPhysics()
    {
        TimeToJumpApex = Mathf.Max(0.05f, TimeToJumpApex);
        JumpHeight = Mathf.Max(0.1f, JumpHeight);

        Gravity = -(2f * JumpHeight) / (TimeToJumpApex * TimeToJumpApex);
        InitialJumpVelocity = Mathf.Abs(Gravity) * TimeToJumpApex;

        float airJumpHeight = JumpHeight * AirJumpHeightMultiplier;
        InitialAirJumpVelocity = Mathf.Sqrt(2f * Mathf.Abs(Gravity) * airJumpHeight);

        DashDuration = Mathf.Max(0.02f, DashDuration);
        DashDistance = Mathf.Max(0.1f, DashDistance);
        DashSpeed = DashDistance / DashDuration;
    }
}