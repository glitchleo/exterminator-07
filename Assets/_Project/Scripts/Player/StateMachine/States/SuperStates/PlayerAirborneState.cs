using UnityEngine;

public abstract class PlayerAirborneState : PlayerState
{
    protected PlayerAirborneState(PlayerController player, PlayerStateMachine stateMachine)
        : base(player, stateMachine) { }

    public override void LogicUpdate()
    {
        base.LogicUpdate();

        // Refresh wall coyote window whenever brushing a wall in mid-air (outside wall-jump lock)
        if (!Player.IsWallJumpLocked && Sensors.IsTouchingWall)
        {
            Player.SetLastWallDirection(Sensors.WallDirection);
            Player.ResetWallCoyoteTimer();
        }
        else
        {
            Player.TickWallCoyoteTimer(Time.deltaTime);
        }

        float xInput = Input.MoveInput.x;

        if (!Player.IsWallJumpLocked)
        {
            Player.CheckIfShouldFlip(xInput);
        }

        // 1. Mid-Air Dash trigger (overrides jump lock and air drift immediately)
        if (Input.HasBufferedDash(Stats.DashBufferTime) && Player.CanDash)
        {
            StateMachine.ChangeState(Player.DashState);
            return;
        }

        // 2. Variable Jump Height: cut upward momentum when jump button is released early
        bool canCutJump = !Player.IsWallJumpLocked || Stats.AllowWallJumpCut;
        if (canCutJump && Input.JumpReleasedThisFrame && Player.CurrentVelocity.y > 0f)
        {
            Player.SetVelocityY(Player.CurrentVelocity.y * Stats.JumpCutMultiplier);
        }

        // 3. Airborne Jump Priority: Ledge Coyote -> Wall Jump -> Air Double Jump
        if (Input.HasBufferedJump(Stats.JumpBufferTime))
        {
            if (Player.CanCoyoteJump)
            {
                Player.JumpState.SetAsAirJump(false);
                StateMachine.ChangeState(Player.JumpState);
                return;
            }

            if (Player.CanWallJump && Player.EffectiveWallDirection != 0)
            {
                Player.WallJumpState.SetWallDirection(Player.EffectiveWallDirection);
                StateMachine.ChangeState(Player.WallJumpState);
                return;
            }

            if (Player.CanAirJump)
            {
                Player.UseAirJump();
                Player.JumpState.SetAsAirJump(true);
                StateMachine.ChangeState(Player.JumpState);
                return;
            }
        }

        // 4. Enter WallSlideState when falling against a wall while holding toward it
        if (!Player.IsWallJumpLocked && !Sensors.IsGrounded && Player.CurrentVelocity.y <= 0f)
        {
            bool latchRight = Sensors.IsTouchingWallRight && xInput > 0.01f;
            bool latchLeft = Sensors.IsTouchingWallLeft && xInput < -0.01f;

            if (latchRight || latchLeft)
            {
                StateMachine.ChangeState(Player.WallSlideState);
                return;
            }
        }

        // 5. Landing check (vy <= 0.05f prevents snapping back to ground on takeoff frame)
        if (Sensors.IsGrounded && Player.CurrentVelocity.y <= 0.05f)
        {
            if (Mathf.Abs(xInput) > 0.01f)
            {
                StateMachine.ChangeState(Player.MoveState);
            }
            else
            {
                StateMachine.ChangeState(Player.IdleState);
            }
        }
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        // Preserve diagonal kick-off trajectory while WallJumpLockTimer is active
        if (!Player.IsWallJumpLocked)
        {
            ApplyAirHorizontalMovement();
        }

        // Prevent sticking to ceilings during apex hang if head collides with a roof
        if (Sensors.HitCeiling && Player.CurrentVelocity.y > 0f)
        {
            Player.SetVelocityY(0f);
        }

        ApplyCustomGravity();
    }

    private void ApplyAirHorizontalMovement()
    {
        float xInput = Input.MoveInput.x;
        float maxSpeed = Input.SprintHeld ? Stats.SprintSpeed : Stats.WalkSpeed;
        float targetVelocityX = xInput * maxSpeed;

        float rate = Mathf.Abs(targetVelocityX) > 0.01f
            ? Stats.AirAcceleration
            : Stats.AirDeceleration;

        float newX = Mathf.MoveTowards(
            Player.CurrentVelocity.x,
            targetVelocityX,
            rate * Time.fixedDeltaTime
        );
        Player.SetVelocityX(newX);
    }

    private void ApplyCustomGravity()
    {
        float vy = Player.CurrentVelocity.y;
        float gravityMultiplier = 1f;

        if (Mathf.Abs(vy) < Stats.ApexHangThreshold)
        {
            gravityMultiplier = Stats.ApexGravityMultiplier;
        }
        else if (vy < 0f)
        {
            gravityMultiplier = Stats.FallGravityMultiplier;
        }

        vy += Stats.Gravity * gravityMultiplier * Time.fixedDeltaTime;
        vy = Mathf.Max(vy, -Stats.MaxFallSpeed);

        Player.SetVelocityY(vy);
    }
}