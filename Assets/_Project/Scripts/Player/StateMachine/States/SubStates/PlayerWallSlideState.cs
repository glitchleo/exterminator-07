using UnityEngine;

public class PlayerWallSlideState : PlayerState
{
    private int _wallDirection;

    public PlayerWallSlideState(PlayerController player, PlayerStateMachine stateMachine)
        : base(player, stateMachine) { }

    public override void Enter()
    {
        base.Enter();

        _wallDirection = Sensors.WallDirection;
        Player.SetLastWallDirection(_wallDirection);
        Player.ResetWallCoyoteTimer();

        if (Stats.ResetAirJumpsOnWallSlide)
        {
            Player.ResetAirJumps();
        }

        if (Stats.ResetAirDashesOnWallSlide)
        {
            Player.ResetAirDashes();
        }

        // Stop pushing into the wall and turn character visuals outward ready to jump/dash
        Player.SetVelocityX(0f);
        Player.ForceFlip(-_wallDirection);
    }

    public override void LogicUpdate()
    {
        base.LogicUpdate();

        // Keep wall-jump coyote window refreshed while actively sliding
        Player.ResetWallCoyoteTimer();

        // 1. Wall Dash trigger (dashes outward away from the wall unless steering otherwise)
        if (Input.HasBufferedDash(Stats.DashBufferTime) && Player.CanDash)
        {
            StateMachine.ChangeState(Player.DashState);
            return;
        }

        // 2. Wall Jump trigger
        if (Input.HasBufferedJump(Stats.JumpBufferTime))
        {
            Player.WallJumpState.SetWallDirection(_wallDirection);
            StateMachine.ChangeState(Player.WallJumpState);
            return;
        }

        // 3. Reached ground while sliding
        if (Sensors.IsGrounded)
        {
            StateMachine.ChangeState(Player.IdleState);
            return;
        }

        // 4. Detached from wall or released directional input toward the wall
        bool stillTouchingWall = (_wallDirection == 1 && Sensors.IsTouchingWallRight)
                              || (_wallDirection == -1 && Sensors.IsTouchingWallLeft);
        bool holdingTowardWall = Mathf.Abs(Input.MoveInput.x) > 0.01f
                              && Mathf.Sign(Input.MoveInput.x) == _wallDirection;

        if (!stillTouchingWall || !holdingTowardWall)
        {
            StateMachine.ChangeState(Player.InAirState);
        }
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        float targetSlideSpeed = Input.MoveInput.y < -0.5f
            ? Stats.WallFastSlideSpeed
            : Stats.WallSlideSpeed;

        float newY = Mathf.MoveTowards(
            Player.CurrentVelocity.y,
            -targetSlideSpeed,
            Stats.WallSlideAcceleration * Time.fixedDeltaTime
        );

        Player.SetVelocityX(0f);
        Player.SetVelocityY(newY);
    }
}