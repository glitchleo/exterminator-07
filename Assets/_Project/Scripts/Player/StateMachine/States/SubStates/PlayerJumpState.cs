public class PlayerJumpState : PlayerAirborneState
{
    private bool _isAirJump;

    public PlayerJumpState(PlayerController player, PlayerStateMachine stateMachine)
        : base(player, stateMachine) { }

    public void SetAsAirJump(bool isAirJump)
    {
        _isAirJump = isAirJump;
    }

    public override void Enter()
    {
        base.Enter();

        // Consume jump buffer and invalidate coyote time so neither can double-fire
        Input.ConsumeJump();
        Player.ConsumeCoyoteTime();

        float jumpVelocity = _isAirJump
            ? Stats.InitialAirJumpVelocity
            : Stats.InitialJumpVelocity;

        Player.SetVelocityY(jumpVelocity);

        // Immediately hand off ongoing flight & gravity integration to InAirState
        StateMachine.ChangeState(Player.InAirState);
    }
}