public abstract class PlayerGroundedState : PlayerState
{
    protected PlayerGroundedState(PlayerController player, PlayerStateMachine stateMachine)
        : base(player, stateMachine) { }

    public override void Enter()
    {
        base.Enter();
        Player.ResetAirJumps();
        Player.ResetCoyoteTimer();
    }

    public override void LogicUpdate()
    {
        base.LogicUpdate();

        // 1. Trigger primary ground jump (including buffered pre-land jump presses)
        if (Input.HasBufferedJump(Stats.JumpBufferTime))
        {
            Player.JumpState.SetAsAirJump(false);
            StateMachine.ChangeState(Player.JumpState);
            return;
        }

        // 2. Walked off a ledge -> enter InAirState with Coyote Time still active
        if (!Sensors.IsGrounded)
        {
            StateMachine.ChangeState(Player.InAirState);
        }
    }
}