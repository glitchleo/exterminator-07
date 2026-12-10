using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(PlayerInputHandler))]
public class PlayerController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerMovementStats _stats;
    [SerializeField] private Transform _visualsTransform;

    public PlayerMovementStats Stats => _stats;
    public PlayerInputHandler Input { get; private set; }
    public Rigidbody2D Rb { get; private set; }

    public PlayerStateMachine StateMachine { get; private set; }
    public PlayerIdleState IdleState { get; private set; }
    public PlayerMoveState MoveState { get; private set; }

    public int FacingDirection { get; private set; } = 1; // 1 = Right, -1 = Left
    public Vector2 CurrentVelocity => Rb.linearVelocity;

    private void Awake()
    {
        Rb = GetComponent<Rigidbody2D>();
        Input = GetComponent<PlayerInputHandler>();

        StateMachine = new PlayerStateMachine();
        IdleState = new PlayerIdleState(this, StateMachine);
        MoveState = new PlayerMoveState(this, StateMachine);
    }

    private void Start()
    {
        StateMachine.Initialize(IdleState);
    }

    private void Update()
    {
        StateMachine.CurrentState.LogicUpdate();
    }

    private void FixedUpdate()
    {
        StateMachine.CurrentState.PhysicsUpdate();
    }

    public void SetVelocityX(float velocityX)
    {
        Rb.linearVelocity = new Vector2(velocityX, Rb.linearVelocity.y);
    }

    public void CheckIfShouldFlip(float xInput)
    {
        if (xInput > 0.01f && FacingDirection != 1)
        {
            Flip(1);
        }
        else if (xInput < -0.01f && FacingDirection != -1)
        {
            Flip(-1);
        }
    }

    private void Flip(int newDirection)
    {
        FacingDirection = newDirection;
        if (_visualsTransform != null)
        {
            _visualsTransform.localScale = new Vector3(FacingDirection, 1f, 1f);
        }
    }
}