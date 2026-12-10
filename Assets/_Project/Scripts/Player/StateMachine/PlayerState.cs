public abstract class PlayerState
{
    protected readonly PlayerController Player;
    protected readonly PlayerStateMachine StateMachine;
    protected readonly PlayerMovementStats Stats;
    protected readonly PlayerInputHandler Input;

    protected PlayerState(PlayerController player, PlayerStateMachine stateMachine)
    {
        Player = player;
        StateMachine = stateMachine;
        Stats = player.Stats;
        Input = player.Input;
    }

    public virtual void Enter() { }
    public virtual void Exit() { }
    public virtual void LogicUpdate() { }
    public virtual void PhysicsUpdate() { }
}