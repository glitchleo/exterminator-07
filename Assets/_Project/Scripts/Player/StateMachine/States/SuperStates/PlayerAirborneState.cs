using Unity.VisualScripting;
using UnityEngine;

public abstract class PlayerAirborneState : PlayerState
{
    protected PlayerAirborneState(PlayerController player, PlayerStateMachine stateMachine) 
        : base(player, stateMachine) {}

    public override void LogicUpdate()
    {
        base.LogicUpdate();

        float xInput = Input.MoveInput.x;
        Player.CheckIfShouldFlip(xInput);

        if (Input.JumpReleasedThisFrame && Player.CurrentVelocity.y > 0f)
        {
            Player.SetVelocityY(Player.CurrentVelocity.y * Stats.JumpCutMultiplier);
        }

        if (Input.HasBufferedJump(Stats.JumpBufferTime))
        {
            if (Player.CanCoyoteJump)
            {
                Player.JumpState.SetAsAirJump(false);
                StateMachine.ChangeState(Player.JumpState);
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

        if (Sensors.isGrounded && Player.CurrentVelocity.y <= 0.05f)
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

        ApplyAirHorizontalMovement();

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
            gravityMultiplier = Stats.ApexGragityMultiplier;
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
