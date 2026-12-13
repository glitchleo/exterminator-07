using UnityEngine;

public class PlayerSensors : MonoBehaviour
{
    [Header("Layer Mask")]
    [SerializeField] private LayerMask _groundLayer;
    [SerializeField] private LayerMask _wallLayer;

    [Header("Ground Check Box")]
    [SerializeField] private Vector2 _groundCheckOffset = new Vector2(0f, -1.02f);
    [SerializeField] private Vector2 _groundCheckSize = new Vector2(0.82f, 0.08f);

    [Header("Ceiling Check Box")]
    [SerializeField] private Vector2 _ceilingCheckOffset = new Vector2(0f, 1.02f);
    [SerializeField] private Vector2 _ceilingCheckSize = new Vector2(0.75f, 0.08f);

    [Header("Wall Check Box (Mirrored Left & Right)")]
    [SerializeField] private Vector2 _wallCheckOffset = new Vector2(0.52f, 0f);
    [SerializeField] private Vector2 _wallCheckSize = new Vector2(0.08f, 1.4f);

    public bool isGrounded { get; private set; }
    public bool HitCeiling { get; private set; }
    public bool isTouchingWallRight { get; private set; }
    public bool isTouchingWallLeft { get; private set; }
    public bool isTouchingWall => isTouchingWallRight || isTouchingWallLeft;
    public int WallDirection { get; private set; }

    public void CheckAllSensors()
    {
        isGrounded = CheckGround();
        HitCeiling = CheckCeiling();

        isTouchingWallRight = CheckWall(1);
        isTouchingWallLeft = CheckWall(-1);

        if (isTouchingWallRight)
        {
            WallDirection = 1;
        }
        else if (isTouchingWallLeft)
        {
            WallDirection = -1;
        }
        else
        {
            WallDirection = 0;
        }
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
        Gizmos.color = isGrounded ? Color.green : Color.red;
        Vector2 groundOrigin = (Vector2)transform.position + _groundCheckOffset;
        Gizmos.DrawWireCube(groundOrigin, _groundCheckSize);

        Gizmos.color = HitCeiling ? Color.yellow : Color.cyan;
        Vector2 ceilingOrigin = (Vector2)transform.position + _ceilingCheckOffset;
        Gizmos.DrawWireCube(ceilingOrigin, _ceilingCheckSize);

        Gizmos.color = isTouchingWallRight ? Color.magenta : Color.white;
        Vector2 rightOrigin = (Vector2)transform.position + new Vector2(_wallCheckOffset.x, _wallCheckOffset.y);
        Gizmos.DrawWireCube(rightOrigin, _wallCheckSize);

        Gizmos.color = isTouchingWallLeft ? Color.magenta : Color.white;
        Vector2 leftOrigin = (Vector2)transform.position + new Vector2(-_wallCheckOffset.x, _wallCheckOffset.y);
        Gizmos.DrawWireCube(leftOrigin, _wallCheckSize);

    }
}
