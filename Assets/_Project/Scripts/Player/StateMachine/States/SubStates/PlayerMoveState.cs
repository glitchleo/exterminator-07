using UnityEngine;

public class PlayerMoveState : PlayerGroundedState
{
    public PlayerMoveState(PlayerController player, PlayerStateMachine stateMachine)
        : base(player, stateMachine) { }

    public override void LogicUpdate()
    {
        base.LogicUpdate();
        if (StateMachine.CurrentState != this) return;

        float xInput = Input.MoveInput.x;
        Player.CheckIfShouldFlip(xInput);

        // Return to IdleState when input is released and character has nearly stopped
        if (Mathf.Abs(xInput) <= 0.01f && Mathf.Abs(Player.CurrentVelocity.x) <= 0.05f)
        {
            StateMachine.ChangeState(Player.IdleState);
        }
    }

    public override void PhysicsUpdate()
    {
        float xInput = Input.MoveInput.x;
        float maxSpeed = Input.SprintHeld ? Stats.SprintSpeed : Stats.WalkSpeed;
        float targetVelocityX = xInput * maxSpeed;

        // Use acceleration when speeding up, deceleration when stopping or turning around
        float rate = Mathf.Abs(targetVelocityX) > 0.01f
            ? Stats.GroundAcceleration
            : Stats.GroundDeceleration;

        float newX = Mathf.MoveTowards(
            Player.CurrentVelocity.x,
            targetVelocityX,
            rate * Time.fixedDeltaTime
        );
        Player.SetVelocityX(newX);
    }
}