public abstract class PlayerGroundedState : PlayerState
{
    protected PlayerGroundedState(PlayerController player, PlayerStateMachine stateMachine)
        : base(player, stateMachine) {}

    public override void Enter()
    {
        base.Enter();
        Player.ResetAirJumps();
        Player.ResetCoyoteTimer();
    }

    public override void LogicUpdate()
    {
        base.LogicUpdate();

        if (Input.HasBufferedJump(Stats.JumpBufferTime))
        {
            Player.JumpState.SetAsAirJump(false);
            StateMachine.ChangeState(Player.JumpState);
            return;
        }

        if (!Sensors.isGrounded)
        {
            StateMachine.ChangeState(Player.InAirState);
        }
    }
}
