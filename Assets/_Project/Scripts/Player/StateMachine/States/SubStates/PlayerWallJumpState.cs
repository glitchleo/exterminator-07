using UnityEngine;

public class PlayerWallJumpState : PlayerAirborneState
{
    private int _wallDirection;

    public PlayerWallJumpState(PlayerController player, PlayerStateMachine stateMachine)
        : base(player, stateMachine) { }

    public void SetWallDirection(int wallDirection)
    {
        _wallDirection = wallDirection;
    }

    public override void Enter()
    {
        base.Enter();

        // Consume jump input and coyote windows so a single press cannot double-fire
        Input.ConsumeJump();
        Player.ConsumeCoyoteTime();
        Player.ConsumeWallCoyoteTime();
        Player.StartWallJumpLock();

        int jumpAwayDirection = -_wallDirection;
        Player.ForceFlip(jumpAwayDirection);

        Player.SetVelocity(new Vector2(
            jumpAwayDirection * Stats.WallJumpVelocity.x,
            Stats.WallJumpVelocity.y
        ));
    }

    public override void LogicUpdate()
    {
        Player.TickWallJumpLockTimer(Time.deltaTime);

        base.LogicUpdate();
        if (StateMachine.CurrentState != this) return;

        // Hand off to normal InAirState once the anti-regrab input lock finishes
        if (!Player.IsWallJumpLocked)
        {
            StateMachine.ChangeState(Player.InAirState);
        }
    }
}