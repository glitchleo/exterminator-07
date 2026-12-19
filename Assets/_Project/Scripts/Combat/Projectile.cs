using System;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class Projectile : MonoBehaviour
{
    private Rigidbody2D _rb;
    private Collider2D _collider;

    private DamageInfo _damageInfo;
    private Vector2 _direction;
    private float _speed;
    private float _expireTime;
    private bool _initialized;
    private bool _hasHit;

    private LayerMask _hurtboxLayers;
    private LayerMask _environmentLayers;
    private ContactFilter2D _sweepFilter;
    private readonly RaycastHit2D[] _hitBuffer = new RaycastHit2D[4];

    private Vector2 _previousPosition;
    private Action<DamageInfo> _onHitTarget;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _collider = GetComponent<Collider2D>();

        _rb.bodyType = RigidbodyType2D.Dynamic;
        _rb.gravityScale = 0f;
        _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        _rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        _collider.isTrigger = true;
    }

    public void Initialize(
        DamageInfo damageInfo,
        Vector2 direction,
        float speed,
        float lifetime,
        LayerMask hurtboxLayers,
        LayerMask environmentLayers,
        Action<DamageInfo> onHitTarget = null)
    {
        _damageInfo = damageInfo;
        _direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;
        _speed = speed;
        _expireTime = Time.time + lifetime;
        _hurtboxLayers = hurtboxLayers;
        _environmentLayers = environmentLayers;
        _onHitTarget = onHitTarget;

        _sweepFilter = new ContactFilter2D
        {
            useTriggers = true,
            useLayerMask = true,
            layerMask = _hurtboxLayers | _environmentLayers
        };

	        float angle = Mathf.Atan2(_direction.y, _direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);

        _previousPosition = _rb.position;
        _rb.linearVelocity = _direction * _speed;
        _hasHit = false;
        _initialized = true;
    }

    private void Update()
    {
        if (!_initialized || _hasHit)
            return;

        if (Time.time >= _expireTime)
        {
            DestroyProjectile();
        }
    }

    private void FixedUpdate()
    {
        if (!_initialized || _hasHit)
            return;

        Vector2 currentPosition = _rb.position;
        Vector2 delta = currentPosition - _previousPosition;
        float distance = delta.magnitude;

        // Sweep from previous to current position so fast shots never tunnel through thin walls
        if (distance > 0.0001f)
        {
            int hitCount = Physics2D.Raycast(_previousPosition, delta / distance, _sweepFilter, _hitBuffer, distance);
            if (hitCount > 0)
            {
                int closestIndex = -1;
                float closestDistance = float.MaxValue;

                for (int i = 0; i < hitCount; i++)
                {
                    Collider2D col = _hitBuffer[i].collider;
                    if (col == null || col == _collider)
                        continue;

                    if (_hitBuffer[i].distance < closestDistance)
                    {
                        closestDistance = _hitBuffer[i].distance;
                        closestIndex = i;
                    }
                }

                if (closestIndex >= 0)
                {
                    ProcessHit(_hitBuffer[closestIndex].collider, _hitBuffer[closestIndex].point);
                    return;
                }
            }
        }

        _previousPosition = currentPosition;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!_initialized || _hasHit || other == _collider)
            return;

        ProcessHit(other, other.ClosestPoint(transform.position));
    }

    private void ProcessHit(Collider2D other, Vector2 hitPoint)
    {
        if (_hasHit || other == null)
            return;

        int layerBit = 1 << other.gameObject.layer;

        // 1. Check Hurtbox hit
        if ((layerBit & _hurtboxLayers) != 0 &&
            other.TryGetComponent(out Hurtbox hurtbox) &&
            hurtbox.Owner != null &&
            !hurtbox.Owner.IsDead)
        {
            _hasHit = true;

            DamageInfo finalInfo = _damageInfo;
            finalInfo.HitPoint = hitPoint;
            finalInfo.KnockbackDirection = _direction;

            hurtbox.ReceiveHit(finalInfo);
            _onHitTarget?.Invoke(finalInfo);
            DestroyProjectile();
            return;
        }

        // 2. Check Ground / Wall impact
        if ((layerBit & _environmentLayers) != 0)
        {
            _hasHit = true;
            DestroyProjectile();
        }
    }

    private void DestroyProjectile()
    {
        _initialized = false;
        _rb.linearVelocity = Vector2.zero;
        Destroy(gameObject);
    }
}