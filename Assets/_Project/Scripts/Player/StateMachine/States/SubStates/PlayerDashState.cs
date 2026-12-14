using UnityEngine;

public class PlayerDashState : PlayerState
{
    private int _dashDirection;
    private float _dashTimer;

    public PlayerDashState(PlayerController player, PlayerStateMachine stateMachine)
        : base(player, stateMachine) { }

    public override void Enter()
    {
        base.Enter();

        Input.ConsumeDash();
        Player.StartDashCooldown();
        Player.ConsumeCoyoteTime();
        Player.ConsumeWallCoyoteTime();
        Player.ClearWallJumpLock();

        // Use held horizontal input if available, otherwise dash in current facing direction
        _dashDirection = Mathf.Abs(Input.MoveInput.x) > 0.01f
            ? (int)Mathf.Sign(Input.MoveInput.x)
            : Player.FacingDirection;

        Player.ForceFlip(_dashDirection);

        if (!Sensors.IsGrounded)
        {
            Player.UseAirDash();
        }

        _dashTimer = Stats.DashDuration;
        Player.SetVelocity(new Vector2(_dashDirection * Stats.DashSpeed, 0f));
    }

    public override void LogicUpdate()
    {
        base.LogicUpdate();

        _dashTimer -= Time.deltaTime;

        // Optional Dash-Jump Cancel (wave-dash / responsive jump out of dash)
        if (Stats.AllowDashJumpCancel && Input.HasBufferedJump(Stats.JumpBufferTime))
        {
            if (Sensors.IsGrounded || Player.CanCoyoteJump)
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
        }

        // End dash once duration expires
        if (_dashTimer <= 0f)
        {
            if (Sensors.IsGrounded)
            {
                if (Mathf.Abs(Input.MoveInput.x) > 0.01f)
                {
                    StateMachine.ChangeState(Player.MoveState);
                }
                else
                {
                    StateMachine.ChangeState(Player.IdleState);
                }
            }
            else
            {
                StateMachine.ChangeState(Player.InAirState);
            }
        }
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        float desiredStepDistance = Stats.DashSpeed * Time.fixedDeltaTime;
        float safeStepDistance = Sensors.GetSafeDashDistance(_dashDirection, desiredStepDistance);
        float safeSpeed = safeStepDistance / Time.fixedDeltaTime;

        Player.SetVelocity(new Vector2(_dashDirection * safeSpeed, 0f));
    }

    public override void Exit()
    {
        base.Exit();

        // Dampen horizontal exit speed so the player doesn't overshoot small ledges
        Player.SetVelocityX(Player.CurrentVelocity.x * Stats.DashEndHorizontalMultiplier);
    }
}