using UnityEngine;
using System.Collections;

[RequireComponent(typeof(Health))]
public class TrainingDummy : MonoBehaviour
{
    [Header("Visual FeedBack")]
    [SerializeField] private SpriteRenderer _spriteRenderer;
    [SerializeField] private Color _hitFlashColor = Color.white;
    [SerializeField] private Color _staggerColor = new Color(1f, 0.75f, 0.2f);
    [SerializeField] private float _flashDuration = 0.10f;
    [SerializeField] private float _respawnDelay = 2.0f;

    private Health _health;
    private Color _originalColor;
    private Coroutine _flashRoutine;

    private void Awake()
    {
        _health = GetComponent<Health>();

        if (_spriteRenderer == null)
        {
            _spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        if (_spriteRenderer != null)
        {
            _originalColor = _spriteRenderer.color;
        }
    }

    private void OnEnable()
    {
        _health.OnDamaged += HandleDamaged;
        _health.OnFractureBroken += HandleFractureBroken;
        _health.OnDied += HandleDied;
    }

    private void OnDisable()
    {
        _health.OnDamaged -= HandleDamaged;
        _health.OnFractureBroken -= HandleFractureBroken;
        _health.OnDied -= HandleDied;
    }

    private void HandleDamaged(DamageInfo info)
    {
        Debug.Log($"[TrainingDummy] took {info.Damage:F1} dmg | HP:{_health.CurrentHealth:F1}/{_health.MaxHealth:F1} | Fracture: {_health.CurrentFracture:F1}/{_health.MaxFracture:F1}");
        TriggerFlash(_hitFlashColor, _flashDuration);
    }
    private void HandleFractureBroken()
    {
        Debug.Log("[TrainingDummy] FRACTURE BROKEN - Staggered!");
        TriggerFlash(_staggerColor, 0.45f);
    }
    private void HandleDied()
    {
        Debug.Log("[TrainingDummy] Defeated! Resseting in 2 seconds...");
        if (_spriteRenderer != null)
        {
            _spriteRenderer.color = new Color(_originalColor.r, _originalColor.g, _originalColor.b, 0.25f);
        }

        StartCoroutine(ResetDummyRoutine());
    }

    private void TriggerFlash(Color flashColor, float duration)
    {
        if (_spriteRenderer == null)
        {
            return;
        }

        if (_flashRoutine != null)
        {
            StopCoroutine(_flashRoutine);
        }

        _flashRoutine = StartCoroutine(FlashRoutine(flashColor, duration));
    }

    private IEnumerator FlashRoutine(Color flashColor, float duration)
    {
        _spriteRenderer.color = flashColor;
        yield return new WaitForSeconds(duration);

        if (!_health.IsDead)
        {
            _spriteRenderer.color = _originalColor;
        }
    }

    private IEnumerator ResetDummyRoutine()
    {
        yield return new WaitForSeconds(_respawnDelay);
        _health.RestoreFullHealth();

        if (_spriteRenderer != null)
        {
            _spriteRenderer.color = _originalColor;
        }
    }
}
