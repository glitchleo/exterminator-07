public abstract class PlayerState
{
    protected readonly PlayerController Player;
    protected readonly PlayerStateMachine StateMachine;
    protected readonly PlayerMovementStats Stats;
    protected readonly PlayerInputHandler Input;
    protected readonly PlayerSensors Sensors;

    protected PlayerState(PlayerController player, PlayerStateMachine stateMachine)
    {
        Player = player;
        StateMachine = stateMachine;
        Stats = player.Stats;
        Input = player.Input;
        Sensors = player.Sensors;
    }

    public virtual void Enter() { }
    public virtual void Exit() { }
    public virtual void LogicUpdate() { }
    public virtual void PhysicsUpdate() { }
}