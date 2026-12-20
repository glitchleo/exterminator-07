using UnityEngine;

/// <summary>
/// Reusable committed-action state for grounded Repair Core channels, Parry stances,
/// or optional locked conversions. Prevents movement states from overwriting velocity
/// while still applying gravity if the player leaves the floor.
/// </summary>
public class PlayerActionState : PlayerState
{
    public PlayerActionState(PlayerController player, PlayerStateMachine stateMachine)
        : base(player, stateMachine) { }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        float newX = Mathf.MoveTowards(
            Player.CurrentVelocity.x,
            0f,
            Stats.GroundDeceleration * Time.fixedDeltaTime
        );
        Player.SetVelocityX(newX);

        if (!Player.Sensors.IsGrounded)
        {
            float vy = Player.CurrentVelocity.y;
            vy += Stats.Gravity * Stats.FallGravityMultiplier * Time.fixedDeltaTime;
            vy = Mathf.Max(vy, -Stats.MaxFallSpeed);
            Player.SetVelocityY(vy);
        }
    }
}