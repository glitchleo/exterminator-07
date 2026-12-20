using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;

[RequireComponent(typeof(PlayerController), typeof(PlayerInputHandler), typeof(PlayerSensors))]
[RequireComponent(typeof(PlayerResources), typeof(Health), typeof(PlayerCombatController))]
public class PlayerCombatActions : MonoBehaviour
{
    public enum CombatAction
    {
        None,
        ParryActive,
        ParryMissedRecovery,
        ConvertingEnergy,
        Repairing
    }

    [Header("Parry & Perfect Parry")]
    [SerializeField] private float _parryBufferTime = 0.10f;
    [Tooltip("Total active deflection window in seconds.")]
    [SerializeField] private float _parryWindow = 0.20f;
    [Tooltip("Initial sub-window that counts as a Perfect Parry.")]
    [SerializeField] private float _perfectParryWindow = 0.09f;
    [Tooltip("Recovery penalty applied only when a parry whiffs.")]
    [SerializeField] private float _parryMissRecovery = 0.40f;
    [Tooltip("Brief cooldown after a successful parry so multi-hit combos stay chainable.")]
    [SerializeField] private float _parrySuccessCooldown = 0.08f;
    [Tooltip("Short grace i-frames after a successful parry to prevent unfair same-frame multi-hits.")]
    [SerializeField] private float _postParryGraceDuration = 0.10f;
    [SerializeField] private bool _allowParryToCancelAttack = true;
    [SerializeField] private bool _lockGroundedMovementOnParry = true;

    [Header("Parry Rewards & Attacker Punishment")]
    [SerializeField] private float _standardParryKineticGain = 28f;
    [SerializeField] private float _perfectParryKineticGain = 50f;
    [SerializeField] private float _standardParryFracture = 25f;
    [SerializeField] private float _perfectParryFracture = 45f;
    [SerializeField] private float _standardParryPushback = 8f;
    [SerializeField] private float _perfectParryPushback = 12f;
    [SerializeField] private float _standardParryHitstop = 0.05f;
    [SerializeField] private float _perfectParryHitstop = 0.095f;

    [Header("Perfect Parry Kinetic Counter-Pulse")]
    [SerializeField] private LayerMask _enemyHurtboxLayers;
    [SerializeField] private float _counterPulseRadius = 3.0f;
    [SerializeField] private float _counterPulseDamage = 10f;
    [SerializeField] private float _counterPulseFracture = 18f;
    [SerializeField] private float _counterPulseKnockback = 10f;

    [Header("Kinetic-to-Weapon Converter")]
    [SerializeField] private float _convertBufferTime = 0.10f;
    [SerializeField] private float _convertChannelDuration = 0.30f;
    [SerializeField] private bool _requireGroundedForConvert = false;
    [SerializeField] private bool _lockMovementDuringConvert = false;
    [SerializeField] private bool _interruptConvertOnDamage = true;

    [Header("Repair Core (Souls-Like Healing)")]
    [SerializeField] private float _repairBufferTime = 0.10f;
    [SerializeField] private float _repairChannelDuration = 1.10f;
    [SerializeField] private bool _requireGroundedForRepair = true;
    [SerializeField] private bool _lockMovementDuringRepair = true;
    [SerializeField] private bool _interruptRepairOnDamage = true;

    [Header("Graybox Visual Feedback (Optional)")]
    [SerializeField] private SpriteRenderer _parryVisual;
    [SerializeField] private Color _perfectParryColor = new Color(1f, 0.9f, 0.25f, 0.85f);
    [SerializeField] private Color _standardParryColor = new Color(0.25f, 0.9f, 1f, 0.70f);
    [SerializeField] private Color _parryMissColor = new Color(0.55f, 0.55f, 0.55f, 0.45f);
    [SerializeField] private GameObject _counterPulseVisual;
    [SerializeField] private float _counterPulseVisualDuration = 0.16f;
    [SerializeField] private GameObject _convertVisual;
    [SerializeField] private GameObject _repairVisual;

    [Header("Optional Juice (Cinemachine 3.x)")]
    [SerializeField] private CinemachineImpulseSource _impulseSource;
    [SerializeField] private float _standardParryShakeForce = 0.25f;
    [SerializeField] private float _perfectParryShakeForce = 0.45f;

    // Cached component references
    private PlayerController _player;
    private PlayerInputHandler _input;
    private PlayerSensors _sensors;
    private PlayerResources _resources;
    private Health _health;
    private PlayerCombatController _combat;

    // Runtime action state
    private CombatAction _activeAction = CombatAction.None;
    private float _actionElapsed;
    private float _actionDuration;
    private float _parryCooldownTimer;
    private bool _hasMovementLock;

    // Zero-allocation Counter-Pulse query state
    private ContactFilter2D _pulseFilter;
    private readonly Collider2D[] _pulseBuffer = new Collider2D[12];
    private readonly HashSet<IDamageable> _pulsedTargets = new HashSet<IDamageable>();
    private Coroutine _pulseVisualRoutine;

    // Public read-only API for HUD, Animation, Audio & PlayerCombatController
    public CombatAction ActiveAction => _activeAction;
    public bool IsBusy => _activeAction != CombatAction.None;
    public bool BlocksWeaponAttacks => _activeAction != CombatAction.None;
    public bool IsParrying => _activeAction == CombatAction.ParryActive;
    public bool IsInPerfectParryWindow =>
        _activeAction == CombatAction.ParryActive && _actionElapsed <= _perfectParryWindow;
    public bool IsConverting => _activeAction == CombatAction.ConvertingEnergy;
    public bool IsRepairing => _activeAction == CombatAction.Repairing;
    public float ActiveActionProgress =>
        _actionDuration > 0f ? Mathf.Clamp01(_actionElapsed / _actionDuration) : 0f;

    // Decoupled combat events
    public event Action OnParryStarted;
    public event Action<bool, DamageInfo> OnParrySucceeded; // (isPerfect, incomingDamage)
    public event Action OnParryMissed;
    public event Action OnConvertStarted;
    public event Action OnConvertCompleted;
    public event Action OnConvertInterrupted;
    public event Action OnConvertRejected;
    public event Action OnRepairStarted;
    public event Action OnRepairCompleted;
    public event Action OnRepairInterrupted;
    public event Action OnRepairRejected;

    private void Awake()
    {
        _player = GetComponent<PlayerController>();
        _input = GetComponent<PlayerInputHandler>();
        _sensors = GetComponent<PlayerSensors>();
        _resources = GetComponent<PlayerResources>();
        _health = GetComponent<Health>();
        _combat = GetComponent<PlayerCombatController>();

        _pulseFilter = new ContactFilter2D
        {
            useTriggers = true,
            useLayerMask = true,
            layerMask = _enemyHurtboxLayers
        };

        HideAllVisuals();
    }

    private void OnValidate()
    {
        _parryWindow = Mathf.Max(0.05f, _parryWindow);
        _perfectParryWindow = Mathf.Clamp(_perfectParryWindow, 0.01f, _parryWindow);
        _convertChannelDuration = Mathf.Max(0.05f, _convertChannelDuration);
        _repairChannelDuration = Mathf.Max(0.1f, _repairChannelDuration);
    }

    private void OnEnable()
    {
        _health.SetDamageInterceptor(TryInterceptIncomingDamage);
        _health.OnDamaged += HandlePlayerDamaged;
        _health.OnDied += CancelActiveAction;
    }

    private void OnDisable()
    {
        _health.ClearDamageInterceptor(TryInterceptIncomingDamage);
        _health.OnDamaged -= HandlePlayerDamaged;
        _health.OnDied -= CancelActiveAction;

        CancelActiveAction();

        if (_pulseVisualRoutine != null)
        {
            StopCoroutine(_pulseVisualRoutine);
            _pulseVisualRoutine = null;
        }
    }

    private void Update()
    {
        if (_health.IsDead)
            return;

        if (_parryCooldownTimer > 0f)
        {
            _parryCooldownTimer = Mathf.Max(0f, _parryCooldownTimer - Time.deltaTime);
        }

        // Cancel active non-parry channels cleanly if a dash or wall-slide takes over externally
        if (_activeAction != CombatAction.None && !CanStartOrMaintainAction())
        {
            CancelActiveAction();
            return;
        }

        if (_activeAction == CombatAction.None)
        {
            HandleIdleInputs();
        }
        else
        {
            UpdateActiveAction();
        }
    }

    // --- Public API ---

    public void CancelActiveAction()
    {
        if (_activeAction == CombatAction.Repairing)
        {
	            OnRepairInterrupted?.Invoke();
        }
        else if (_activeAction == CombatAction.ConvertingEnergy)
        {
            OnConvertInterrupted?.Invoke();
        }

        ResetToIdleAction();
    }

    // --- Input Routing (Priority: Parry -> Repair -> Convert) ---

    private void HandleIdleInputs()
    {
        if (!CanStartOrMaintainAction())
            return;

        // 1. Parry (highest priority — can optionally cancel an active weapon swing)
        if (_input.HasBufferedParry(_parryBufferTime) && _parryCooldownTimer <= 0f)
        {
            bool canCancelSwing = !_combat.IsAttacking || _allowParryToCancelAttack;
            if (canCancelSwing)
            {
                _input.ConsumeParry();
                if (_combat.IsAttacking)
                {
                    _combat.CancelAttack();
                }

                StartParry();
                return;
            }
        }

        // Do not let Heal or Convert accidentally cancel an ongoing weapon swing
        if (_combat.IsAttacking)
            return;

        // 2. Repair Core
        if (_input.HasBufferedRepair(_repairBufferTime))
        {
            _input.ConsumeRepair();
            TryStartRepair();
            return;
        }

        // 3. Kinetic-to-Weapon Converter
        if (_input.HasBufferedConvertEnergy(_convertBufferTime))
        {
            _input.ConsumeConvertEnergy();
            TryStartConvert();
        }
    }

    private bool CanStartOrMaintainAction()
    {
        PlayerState currentState = _player.StateMachine.CurrentState;
        if (currentState is PlayerDashState || currentState is PlayerWallSlideState)
            return false;

        return true;
    }

    // --- Action Transitions ---

    private void StartParry()
    {
        _activeAction = CombatAction.ParryActive;
        _actionElapsed = 0f;
        _actionDuration = _parryWindow;

        if (_lockGroundedMovementOnParry && _sensors.IsGrounded)
        {
            EnterMovementLock();
        }

        UpdateParryVisual(_perfectParryColor, true);
        OnParryStarted?.Invoke();
    }

    private void TryStartRepair()
    {
        if (_requireGroundedForRepair && !_sensors.IsGrounded)
        {
            Debug.Log("[PlayerCombatActions] Repair Core requires standing on solid ground.");
            OnRepairRejected?.Invoke();
            return;
        }

        if (!_resources.CanUseRepairCore)
        {
            string reason = _resources.CurrentRepairCores <= 0
                ? "No Repair Cores remaining."
                : "Hull HP is already full.";
            Debug.Log($"[PlayerCombatActions] Cannot repair: {reason}");
            OnRepairRejected?.Invoke();
            return;
        }

        _activeAction = CombatAction.Repairing;
        _actionElapsed = 0f;
        _actionDuration = _repairChannelDuration;

        if (_lockMovementDuringRepair)
        {
            EnterMovementLock();
        }

        if (_repairVisual != null)
        {
            _repairVisual.SetActive(true);
        }

        Debug.Log($"[PlayerCombatActions] Repairing Hull ({_repairChannelDuration:F2}s channel)...");
        OnRepairStarted?.Invoke();
    }

    private void TryStartConvert()
    {
        if (_requireGroundedForConvert && !_sensors.IsGrounded)
        {
            Debug.Log("[PlayerCombatActions] Converter requires standing on solid ground.");
            OnConvertRejected?.Invoke();
            return;
        }

        if (!_resources.CanConvertKineticToWeapon)
        {
            string reason = _resources.CurrentWeaponEnergy >= _resources.MaxWeaponEnergy
                ? "Weapon Energy capacitor is already full."
                : "Insufficient Raw Kinetic Energy.";
            Debug.Log($"[PlayerCombatActions] Cannot convert energy: {reason}");
            OnConvertRejected?.Invoke();
            return;
        }

        _activeAction = CombatAction.ConvertingEnergy;
        _actionElapsed = 0f;
        _actionDuration = _convertChannelDuration;

        if (_lockMovementDuringConvert && _sensors.IsGrounded)
        {
            EnterMovementLock();
        }

        if (_convertVisual != null)
        {
            _convertVisual.SetActive(true);
        }

        Debug.Log("[PlayerCombatActions] Converting Raw Kinetic Energy -> Weapon Energy...");
        OnConvertStarted?.Invoke();
    }

    private void UpdateActiveAction()
    {
        _actionElapsed += Time.deltaTime;

        if (_activeAction == CombatAction.ParryActive)
        {
            Color activeColor = IsInPerfectParryWindow ? _perfectParryColor : _standardParryColor;
            UpdateParryVisual(activeColor, true);

            if (_actionElapsed >= _actionDuration)
            {
                EnterParryMissedRecovery();
            }

            return;
        }

        if (_actionElapsed < _actionDuration)
            return;

        switch (_activeAction)
        {
            case CombatAction.ParryMissedRecovery:
                ResetToIdleAction();
                break;

            case CombatAction.ConvertingEnergy:
                CompleteConvert();
                break;

            case CombatAction.Repairing:
                CompleteRepair();
                break;
        }
    }

    private void EnterParryMissedRecovery()
    {
        _activeAction = CombatAction.ParryMissedRecovery;
        _actionElapsed = 0f;
        _actionDuration = _parryMissRecovery;

        if (_lockGroundedMovementOnParry && _sensors.IsGrounded)
        {
            EnterMovementLock();
        }

        UpdateParryVisual(_parryMissColor, true);
        Debug.Log($"[PlayerCombatActions] Parry missed — recovery ({_parryMissRecovery:F2}s).");
        OnParryMissed?.Invoke();
    }

    private void CompleteConvert()
    {
        bool converted = _resources.TryConvertKineticToWeaponEnergy();
        ResetToIdleAction();

        if (converted)
        {
            Debug.Log($"[PlayerCombatActions] Converted! Kinetic: {_resources.CurrentKineticEnergy:F0} | Weapon Energy: {_resources.CurrentWeaponEnergy:F0}");
            OnConvertCompleted?.Invoke();
        }
    }

    private void CompleteRepair()
    {
        bool healed = _resources.TryConsumeRepairCore();
        ResetToIdleAction();

        if (healed)
        {
            Debug.Log($"[PlayerCombatActions] Repair complete! HP: {_health.CurrentHealth:F0}/{_health.MaxHealth:F0} | Cores left: {_resources.CurrentRepairCores}/{_resources.MaxRepairCores}");
            OnRepairCompleted?.Invoke();
        }
    }

    // --- Hit Interception (Parry & Perfect Parry) ---

    private bool TryInterceptIncomingDamage(DamageInfo incomingInfo)
    {
        if (_activeAction != CombatAction.ParryActive || !incomingInfo.CanBeParried)
            return false;

        bool isPerfect = IsInPerfectParryWindow;

        // 1. Exit parry cleanly and reward combo chaining instead of triggering missed recovery
        _parryCooldownTimer = _parrySuccessCooldown;
        ResetToIdleAction();
        _health.SetInvulnerableFor(_postParryGraceDuration);

        // 2. Absorb heightened Raw Kinetic Energy
        float kineticReward = isPerfect ? _perfectParryKineticGain : _standardParryKineticGain;
        _resources.AddKineticEnergy(kineticReward);

        // 3. Punish the direct attacker with Fracture and pushback (no HP damage i-frames)
        Health attackerHealth = incomingInfo.Attacker != null
            ? incomingInfo.Attacker.GetComponentInParent<Health>()
            : null;

        if (attackerHealth != null && !attackerHealth.IsDead)
        {
            float fracture = isPerfect ? _perfectParryFracture : _standardParryFracture;
            float pushback = isPerfect ? _perfectParryPushback : _standardParryPushback;
            Vector2 awayDir = ((Vector2)attackerHealth.transform.position - (Vector2)transform.position);
            if (awayDir.sqrMagnitude < 0.0001f)
            {
                awayDir = Vector2.right * _player.FacingDirection;
            }

            attackerHealth.ApplyKnockbackForce(awayDir, pushback);
            attackerHealth.ApplyFracture(fracture);
        }

        // 4. Hitstop & Camera Shake
        float hitstop = isPerfect ? _perfectParryHitstop : _standardParryHitstop;
        float shake = isPerfect ? _perfectParryShakeForce : _standardParryShakeForce;
        HitstopManager.Instance?.TriggerHitstop(hitstop);
        TriggerCameraShake(shake);

        // 5. Perfect Parry emits a radial Kinetic Counter-Pulse to interrupt nearby threats
        if (isPerfect)
        {
            TriggerCounterPulse(attackerHealth);
        }

        Debug.Log(
            $"[PlayerCombatActions] {(isPerfect ? "PERFECT PARRY!" : "Parry!")} " +
            $"+{kineticReward:F0} Kinetic (Total: {_resources.CurrentKineticEnergy:F0})"
        );

        OnParrySucceeded?.Invoke(isPerfect, incomingInfo);
        return true;
    }

    private void TriggerCounterPulse(Health excludedDirectAttacker)
    {
        Vector2 origin = transform.position;
        _pulsedTargets.Clear();

        if (excludedDirectAttacker != null)
        {
            _pulsedTargets.Add(excludedDirectAttacker);
        }

        int hitCount = Physics2D.OverlapCircle(origin, _counterPulseRadius, _pulseFilter, _pulseBuffer);
        for (int i = 0; i < hitCount; i++)
        {
            Collider2D col = _pulseBuffer[i];
            if (col == null)
                continue;

            if (!col.TryGetComponent(out Hurtbox hurtbox) || hurtbox.Owner == null || hurtbox.Owner.IsDead)
                continue;

            if (!_pulsedTargets.Add(hurtbox.Owner))
                continue;

            Vector2 awayDir = (Vector2)col.transform.position - origin;
            if (awayDir.sqrMagnitude < 0.0001f)
            {
                awayDir = Vector2.right * _player.FacingDirection;
            }

            DamageInfo pulseInfo = new DamageInfo(
                damage: _counterPulseDamage,
                fractureDamage: _counterPulseFracture,
                knockbackDirection: awayDir,
                knockbackForce: _counterPulseKnockback,
                hitPoint: col.ClosestPoint(origin),
                attacker: gameObject,
                canBeParried: false
            );

            hurtbox.ReceiveHit(pulseInfo);
        }

        ShowCounterPulseVisual();
    }

    // --- Interruption Handler ---

    private void HandlePlayerDamaged(DamageInfo info)
    {
        if (_activeAction == CombatAction.Repairing && _interruptRepairOnDamage)
        {
            Debug.Log("[PlayerCombatActions] Repair Core interrupted by damage — Core preserved.");
            CancelActiveAction();
            return;
        }

        if (_activeAction == CombatAction.ConvertingEnergy && _interruptConvertOnDamage)
        {
            Debug.Log("[PlayerCombatActions] Energy conversion interrupted by damage — Kinetic preserved.");
            CancelActiveAction();
            return;
        }

        if (_activeAction == CombatAction.ParryActive || _activeAction == CombatAction.ParryMissedRecovery)
        {
            ResetToIdleAction();
        }
    }

    // --- State Machine Lock Helpers ---

    private void EnterMovementLock()
    {
        if (_hasMovementLock)
            return;

        if (_player.StateMachine.CurrentState != _player.ActionState)
        {
            _hasMovementLock = true;
            _player.StateMachine.ChangeState(_player.ActionState);
        }
    }

    private void ExitMovementLock()
    {
        if (!_hasMovementLock)
            return;

        _hasMovementLock = false;

        if (_player != null &&
            _player.StateMachine != null &&
            _player.StateMachine.CurrentState == _player.ActionState)
        {
            PlayerState exitState = _sensors.IsGrounded ? _player.IdleState : _player.InAirState;
            _player.StateMachine.ChangeState(exitState);
        }
    }

    private void ResetToIdleAction()
    {
        _activeAction = CombatAction.None;
        _actionElapsed = 0f;
        _actionDuration = 0f;

        HideActionVisuals();
        ExitMovementLock();
    }

    // --- Visual & Shake Helpers ---

    private void UpdateParryVisual(Color color, bool visible)
    {
        if (_parryVisual == null)
            return;

        _parryVisual.color = color;
        _parryVisual.gameObject.SetActive(visible);
    }

    private void ShowCounterPulseVisual()
    {
        if (_counterPulseVisual == null)
            return;

        if (_pulseVisualRoutine != null)
        {
            StopCoroutine(_pulseVisualRoutine);
        }

        _pulseVisualRoutine = StartCoroutine(CounterPulseVisualRoutine());
    }

    private IEnumerator CounterPulseVisualRoutine()
    {
        float diameter = _counterPulseRadius * 2f;
        _counterPulseVisual.transform.localScale = new Vector3(diameter, diameter, 1f);
        _counterPulseVisual.SetActive(true);

        yield return new WaitForSeconds(_counterPulseVisualDuration);

        _counterPulseVisual.SetActive(false);
        _pulseVisualRoutine = null;
    }

    private void HideActionVisuals()
    {
        if (_parryVisual != null) _parryVisual.gameObject.SetActive(false);
        if (_convertVisual != null) _convertVisual.SetActive(false);
        if (_repairVisual != null) _repairVisual.SetActive(false);
    }

    private void HideAllVisuals()
    {
        HideActionVisuals();
        if (_counterPulseVisual != null) _counterPulseVisual.SetActive(false);
    }

    private void TriggerCameraShake(float force)
    {
        if (_impulseSource != null && force > 0f)
        {
            _impulseSource.GenerateImpulseWithForce(force);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.9f, 0.25f, 0.35f);
        Gizmos.DrawWireSphere(transform.position, _counterPulseRadius);
    }
}