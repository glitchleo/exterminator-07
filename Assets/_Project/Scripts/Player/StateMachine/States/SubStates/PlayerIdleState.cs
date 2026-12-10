using UnityEngine;

public class PlayerIdleState : PlayerState
{
    public PlayerIdleState(PlayerController player, PlayerStateMachine stateMachine)
        : base(player, stateMachine) { }

    public override void LogicUpdate()
    {
        // Switch to MoveState as soon as left/right input is pressed
        if (Mathf.Abs(Input.MoveInput.x) > 0.01f)
        {
            StateMachine.ChangeState(Player.MoveState);
        }
    }

    public override void PhysicsUpdate()
    {
        // Smoothly decelerate horizontal velocity to 0
        float newX = Mathf.MoveTowards(
            Player.CurrentVelocity.x,
            0f,
            Stats.GroundDeceleration * Time.fixedDeltaTime
        );
        Player.SetVelocityX(newX);
    }
}