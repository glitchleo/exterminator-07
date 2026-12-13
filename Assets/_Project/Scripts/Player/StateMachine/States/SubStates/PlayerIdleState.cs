using UnityEngine;

public class PlayerIdleState : PlayerGroundedState
{
    public PlayerIdleState(PlayerController player, PlayerStateMachine stateMachine)
        : base(player, stateMachine) { }

    public override void LogicUpdate()
    {
        base.LogicUpdate();
        if (StateMachine.CurrentState != this) return;

        if (Mathf.Abs(Input.MoveInput.x) > 0.01f)
        {
            StateMachine.ChangeState(Player.MoveState);
        }
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        float newX = Mathf.MoveTowards(
            Player.CurrentVelocity.x,
            0f,
            Stats.GroundDeceleration * Time.fixedDeltaTime
        );
        Player.SetVelocityX(newX);
    }
}