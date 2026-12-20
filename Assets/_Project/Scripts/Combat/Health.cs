using UnityEngine;
using System;
public class Health : MonoBehaviour, IDamageable
{
    [Header("Hull / Health Stats")]
    [SerializeField] private float _maxHealth = 100f;
    [SerializeField] private float _invulnerabilityDuration = 0.5f;

    [Header("Fracture / Stagger (Enemies & Bosses)")]
    [Tooltip("Set to 0 for enteties that cannot be staggered (e.g., Player or static props)")]
    [SerializeField] private float _maxFracture = 0f;
    [SerializeField] private float _fractureDecayDelay = 3f;
    [SerializeField] private float _fractureDecayRate = 12f;

    [Header("Knockback")]
    [SerializeField] private Rigidbody2D _rigidbody;
    [SerializeField] private bool _receiveKnockback = true;
    [Range(0f, 1f)]
    [SerializeField] private float _knockbackResistance = 0f;

    public float MaxHealth => _maxHealth;
    public float CurrentHealth { get; private set; }
    public float HealthNormalized => _maxHealth > 0f ? CurrentHealth / _maxHealth : 0f;

    public float MaxFracture => _maxFracture;
    public float CurrentFracture { get; private set; }
    public float FractureNormalized => _maxFracture > 0f ? CurrentFracture / _maxFracture : 0f;

    public bool IsDead { get; private set; }
    public bool IsInvulnerable => _invulnerabilityTimer > 0f;

    // Decoupled events for UI bars, hit flashes, camera shake, and audio
    public event Action<DamageInfo> OnDamaged;
    public event Action<float> OnHealed;
    public event Action<float, float> OnHealthChanged;
    public event Action<float, float> OnFractureChanged;
    public event Action OnFractureBroken;
    public event Action OnDied;

    private float _invulnerabilityTimer;
    private float _lastHitTime = -100f;

    private Func<DamageInfo, bool> _damageInterceptor;

    private void Awake()
    {
        if (_rigidbody == null)
        {
            _rigidbody = GetComponent<Rigidbody2D>();
        }
        CurrentHealth = _maxHealth;
        CurrentFracture = 0f;
    }

    private void Update()
    {
        if (_invulnerabilityTimer > 0f)
        {
            _invulnerabilityTimer = Mathf.Max(0f, _invulnerabilityTimer - Time.deltaTime);
        }

        // Gradually recover Fracture if the entity hasn't been hit recently
        if (!IsDead && _maxFracture > 0f && CurrentFracture > 0f)
        {
            if (Time.time - _lastHitTime >= _fractureDecayDelay)
            {
                CurrentFracture = Mathf.Max(0f, CurrentFracture - Time.deltaTime * _fractureDecayRate);
                OnFractureChanged?.Invoke(CurrentFracture, _maxFracture);
            }
        }
    }

    public void TakeDamage(DamageInfo info)
    {
        if (IsDead || IsInvulnerable)
            return;

        if (info.Damage <= 0f && info.FractureDamage <= 0f)
            return;

        // Give active defense systems (Parry) first refusal before HP, knockback, or i-frames apply
        if (_damageInterceptor != null && _damageInterceptor.Invoke(info))
            return;

        _lastHitTime = Time.time;

        if (info.Damage > 0f)
        {
            CurrentHealth = Mathf.Max(0f, CurrentHealth - info.Damage);
            OnHealthChanged?.Invoke(CurrentHealth, _maxHealth);
        }

        if (_invulnerabilityDuration > 0f)
        {
            _invulnerabilityTimer = _invulnerabilityDuration;
        }

        ApplyKnockback(info);
        OnDamaged?.Invoke(info);

        if (_maxFracture > 0f && info.FractureDamage > 0f && CurrentHealth > 0f)
        {
            CurrentFracture = Mathf.Min(_maxFracture, CurrentFracture + info.FractureDamage);
            OnFractureChanged?.Invoke(CurrentFracture, _maxFracture);

            if (CurrentFracture >= _maxFracture)
            {
                CurrentFracture = 0f;
                OnFractureChanged?.Invoke(CurrentFracture, _maxFracture);
                OnFractureBroken?.Invoke();
            }
        }

        if (CurrentHealth < 0)
        {
            Die();
        }
    }

    public void Heal(float amount)
    {
        if (IsDead || amount <= 0f)
        {
            return;
        }

        float previousHealth = CurrentHealth;
        CurrentHealth = Mathf.Min(_maxHealth, CurrentHealth + amount);
        float actualHealed = CurrentHealth - previousHealth;

        if (actualHealed > 0f)
        {
            OnHealed?.Invoke(actualHealed);
            OnHealthChanged?.Invoke(CurrentHealth, _maxHealth);
        }
    }

    public void RestoreFullHealth()
    {
        IsDead = false;
        CurrentHealth = _maxHealth;
        CurrentFracture = 0f;
        _invulnerabilityTimer = 0f;

        OnHealthChanged?.Invoke(CurrentHealth, _maxHealth);
        if(_maxFracture > 0f)
        {
            OnFractureChanged?.Invoke(CurrentFracture, _maxFracture);
        }
    }

    public void SetInvulnerableFor(float duration)
    {
        _invulnerabilityTimer = Mathf.Max(_invulnerabilityTimer, duration);
    }

    private void ApplyKnockback(DamageInfo info)
    {
        if (!_receiveKnockback || _rigidbody == null || info.KnockbackForce <= 0f)
        {
            return;
        }
        float effectiveForce = info.KnockbackForce * (1f - _knockbackResistance);
        if (effectiveForce <= 0f)
        {
            return;
        }

        _rigidbody.linearVelocity = info.KnockbackDirection * effectiveForce;
    }

    public void SetDamageInterceptor(Func<DamageInfo, bool> interceptor)
    {
        _damageInterceptor = interceptor;
    }

    public void ClearDamageInterceptor(Func<DamageInfo, bool> interceptor)
    {
        if (_damageInterceptor == interceptor)
        {
            _damageInterceptor = null;
        }
    }

    public void ApplyFracture(float amount)
    {
        if (IsDead || _maxFracture <= 0f || amount <= 0f)
            return;

        _lastHitTime = Time.time;
        CurrentFracture = Mathf.Min(_maxFracture, CurrentFracture + amount);
        OnFractureChanged?.Invoke(CurrentFracture, _maxFracture);

        if (CurrentFracture >= _maxFracture)
        {
            CurrentFracture = 0f;
            OnFractureChanged?.Invoke(CurrentFracture, _maxFracture);
            OnFractureBroken?.Invoke();
        }
    }

    public void ApplyKnockbackForce(Vector2 direction, float force)
    {
        if (IsDead || !_receiveKnockback || _rigidbody == null || force <= 0f)
            return;

        if (direction.sqrMagnitude <= 0.0001f)
            return;

        float effectiveForce = force * (1f - _knockbackResistance);
        if (effectiveForce <= 0f)
            return;

        _rigidbody.linearVelocity = direction.normalized * effectiveForce;
    }   

    private void Die()
    {
        if (IsDead)
        {
            return;
        }

        IsDead = true;
        OnDied?.Invoke();
    }
}
