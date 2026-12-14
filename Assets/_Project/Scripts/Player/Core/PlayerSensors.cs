using UnityEngine;

public class PlayerSensors : MonoBehaviour
{
    [Header("Layer Masks")]
    [SerializeField] private LayerMask _groundLayer;
    [SerializeField] private LayerMask _wallLayer;

    [Header("Ground Check Box")]
    [SerializeField] private Vector2 _groundCheckOffset = new Vector2(0f, -1.02f);
    [SerializeField] private Vector2 _groundCheckSize = new Vector2(0.82f, 0.08f);

    [Header("Ceiling Check Box")]
    [SerializeField] private Vector2 _ceilingCheckOffset = new Vector2(0f, 1.02f);
    [SerializeField] private Vector2 _ceilingCheckSize = new Vector2(0.75f, 0.08f);

    [Header("Wall Check Boxes (Mirrored Left & Right)")]
    [SerializeField] private Vector2 _wallCheckOffset = new Vector2(0.52f, 0f);
    [SerializeField] private Vector2 _wallCheckSize = new Vector2(0.08f, 1.4f);

    [Header("Dash Anti-Tunneling Sweep")]
    [SerializeField] private Vector2 _dashSweepBoxSize = new Vector2(0.92f, 1.85f);
    [SerializeField] private float _dashSkinWidth = 0.04f;

    public bool IsGrounded { get; private set; }
    public bool HitCeiling { get; private set; }
    public bool IsTouchingWallLeft { get; private set; }
    public bool IsTouchingWallRight { get; private set; }
    public bool IsTouchingWall => IsTouchingWallLeft || IsTouchingWallRight;
    public int WallDirection { get; private set; } // -1 = Left, 1 = Right, 0 = None

    public void CheckAllSensors()
    {
        IsGrounded = CheckGround();
        HitCeiling = CheckCeiling();

        IsTouchingWallLeft = CheckWall(-1);
        IsTouchingWallRight = CheckWall(1);

        if (IsTouchingWallRight)
            WallDirection = 1;
        else if (IsTouchingWallLeft)
            WallDirection = -1;
        else
            WallDirection = 0;
    }

    public float GetSafeDashDistance(int direction, float desiredDistance)
    {
        if (direction == 0 || desiredDistance <= 0f)
            return 0f;

        Vector2 castDirection = new Vector2(Mathf.Sign(direction), 0f);
        LayerMask obstacleMask = _groundLayer | _wallLayer;

        RaycastHit2D hit = Physics2D.BoxCast(
            (Vector2)transform.position,
            _dashSweepBoxSize,
            0f,
            castDirection,
            desiredDistance + _dashSkinWidth,
            obstacleMask
        );

        if (hit.collider != null)
        {
            return Mathf.Max(0f, hit.distance - _dashSkinWidth);
        }

        return desiredDistance;
    }

    private bool CheckGround()
    {
        Vector2 origin = (Vector2)transform.position + _groundCheckOffset;
        return Physics2D.OverlapBox(origin, _groundCheckSize, 0f, _groundLayer) != null;
    }

    private bool CheckCeiling()
    {
        Vector2 origin = (Vector2)transform.position + _ceilingCheckOffset;
        return Physics2D.OverlapBox(origin, _ceilingCheckSize, 0f, _groundLayer) != null;
    }

    private bool CheckWall(int direction)
    {
        Vector2 offset = new Vector2(_wallCheckOffset.x * direction, _wallCheckOffset.y);
        Vector2 origin = (Vector2)transform.position + offset;
        return Physics2D.OverlapBox(origin, _wallCheckSize, 0f, _wallLayer) != null;
    }

    private void OnDrawGizmosSelected()
    {
        // Ground sensor gizmo
        Gizmos.color = IsGrounded ? Color.green : Color.red;
        Gizmos.DrawWireCube((Vector2)transform.position + _groundCheckOffset, _groundCheckSize);

        // Ceiling sensor gizmo
        Gizmos.color = HitCeiling ? Color.yellow : Color.cyan;
        Gizmos.DrawWireCube((Vector2)transform.position + _ceilingCheckOffset, _ceilingCheckSize);

        // Left wall sensor gizmo
        Gizmos.color = IsTouchingWallLeft ? Color.magenta : Color.white;
        Vector2 leftOrigin = (Vector2)transform.position + new Vector2(-_wallCheckOffset.x, _wallCheckOffset.y);
        Gizmos.DrawWireCube(leftOrigin, _wallCheckSize);

        // Right wall sensor gizmo
        Gizmos.color = IsTouchingWallRight ? Color.magenta : Color.white;
        Vector2 rightOrigin = (Vector2)transform.position + new Vector2(_wallCheckOffset.x, _wallCheckOffset.y);
        Gizmos.DrawWireCube(rightOrigin, _wallCheckSize);
    }
}