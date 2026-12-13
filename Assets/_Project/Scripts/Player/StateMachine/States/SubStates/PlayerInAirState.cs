using UnityEngine;

public class PlayerInAirState : PlayerAirborneState
{   
    public PlayerInAirState(PlayerController player, PlayerStateMachine stateMachine)
        : base(player, stateMachine){}

    public override void LogicUpdate()
    {
        Player.TickCoyoteTimer(Time.deltaTime);
        base.LogicUpdate();
    }
}
