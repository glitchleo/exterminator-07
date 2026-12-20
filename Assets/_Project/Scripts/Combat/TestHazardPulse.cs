using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Temporary graybox hazard emitter on layer EnemyHitbox for testing Parry,
/// Perfect Parry, unparryable attacks, and Repair Core interruption in MovementGym.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class TestHazardPulse : MonoBehaviour
{
    private enum PulsePhase
    {
        Cooldown,
        Telegraph,
        Active,
        Staggered
    }

    [Header("Linked Dummy / Attacker Owner")]
    [Tooltip("Assign TrainingDummy root so parrying this pulse applies Fracture back to it.")]
    [SerializeField] private GameObject _attackerOwner;

    [Header("Pulse Damage & Timing")]
    [SerializeField] private float _damage = 15f;
    [SerializeField] private float _knockbackForce = 7f;
    [SerializeField] private float _cooldownDuration = 1.6f;
    [SerializeField] private float _telegraphDuration = 0.55f;
    [SerializeField] private float _activeDuration = 0.12f;
    [SerializeField] private float _staggerDuration = 2.0f;
    [Tooltip("If > 0, every Nth pulse is unparryable (magenta telegraph) to test CanBeParried == false.")]
    [SerializeField] private int _unparryableEveryNPulses = 3;

    [Header("Visual Feedback")]
    [SerializeField] private SpriteRenderer _spriteRenderer;
    [SerializeField] private Color _cooldownColor = new Color(0.25f, 0.25f, 0.25f, 0.35f);
    [SerializeField] private Color _parryableTelegraphColor = new Color(1f, 0.85f, 0.15f, 0.7f);
    [SerializeField] private Color _unparryableTelegraphColor = new Color(0.95f, 0.2f, 0.85f, 0.75f);
    [SerializeField] private Color _activeColor = new Color(1f, 0.15f, 0.15f, 0.9f);
    [SerializeField] private Color _staggeredColor = new Color(1f, 0.55f, 0.1f, 0.35f);

    private Collider2D _collider;
    private Health _ownerHealth;
    private readonly HashSet<IDamageable> _hitTargetsThisPulse = new HashSet<IDamageable>();

    private PulsePhase _phase = PulsePhase.Cooldown;
    private float _phaseTimer;
    private int _pulseCount;
    private bool _currentPulseParryable = true;

    private void Awake()
    {
        _collider = GetComponent<Collider2D>();
        _collider.isTrigger = true;
        _collider.enabled = false;

        if (_attackerOwner == null)
        {
            _attackerOwner = gameObject;
        }

        _ownerHealth = _attackerOwner.GetComponent<Health>();

        if (_spriteRenderer == null)
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
        }

        EnterPhase(PulsePhase.Cooldown, _cooldownDuration, _cooldownColor);
    }

    private void OnEnable()
    {
        if (_ownerHealth != null)
        {
            _ownerHealth.OnFractureBroken += HandleOwnerStaggered;
        }
    }

    private void OnDisable()
    {
        if (_ownerHealth != null)
        {
            _ownerHealth.OnFractureBroken -= HandleOwnerStaggered;
        }
    }

    private void Update()
    {
        _phaseTimer -= Time.deltaTime;
        if (_phaseTimer > 0f)
            return;

        switch (_phase)
        {
            case PulsePhase.Cooldown:
            case PulsePhase.Staggered:
                _pulseCount++;
                _currentPulseParryable = _unparryableEveryNPulses <= 0 ||
                                         (_pulseCount % _unparryableEveryNPulses != 0);
                Color telegraphColor = _currentPulseParryable
                    ? _parryableTelegraphColor
                    : _unparryableTelegraphColor;
                EnterPhase(PulsePhase.Telegraph, _telegraphDuration, telegraphColor);
                break;

            case PulsePhase.Telegraph:
                _hitTargetsThisPulse.Clear();
                _collider.enabled = true;
                EnterPhase(PulsePhase.Active, _activeDuration, _activeColor);
                break;

            case PulsePhase.Active:
                _collider.enabled = false;
                EnterPhase(PulsePhase.Cooldown, _cooldownDuration, _cooldownColor);
                break;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryDealDamage(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TryDealDamage(other);
    }

    private void TryDealDamage(Collider2D other)
    {
        if (_phase != PulsePhase.Active)
            return;

        if (!other.TryGetComponent(out Hurtbox hurtbox) || hurtbox.Owner == null || hurtbox.Owner.IsDead)
            return;

        if (!_hitTargetsThisPulse.Add(hurtbox.Owner))
            return;

        Vector2 dir = (Vector2)other.transform.position - (Vector2)transform.position;
        if (dir.sqrMagnitude < 0.0001f)
        {
            dir = Vector2.left;
        }

        DamageInfo info = new DamageInfo(
            damage: _damage,
            fractureDamage: 0f,
            knockbackDirection: dir,
            knockbackForce: _knockbackForce,
            hitPoint: other.ClosestPoint(transform.position),
            attacker: _attackerOwner,
            canBeParried: _currentPulseParryable
        );

        hurtbox.ReceiveHit(info);
    }

    private void HandleOwnerStaggered()
    {
        _collider.enabled = false;
        _hitTargetsThisPulse.Clear();
        EnterPhase(PulsePhase.Staggered, _staggerDuration, _staggeredColor);
    }

    private void EnterPhase(PulsePhase phase, float duration, Color color)
    {
        _phase = phase;
        _phaseTimer = duration;

        if (_spriteRenderer != null)
        {
            _spriteRenderer.color = color;
        }
    }
}