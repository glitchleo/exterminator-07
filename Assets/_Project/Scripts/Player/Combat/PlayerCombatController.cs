using System;
using Unity.Cinemachine;
using UnityEngine;

public enum AttackDirection
{
    Right,
    Left,
    Up,
    Down
}

[RequireComponent(typeof(PlayerController), typeof(PlayerInputHandler), typeof(PlayerSensors))]
[RequireComponent(typeof(PlayerResources), typeof(Health))]
public class PlayerCombatController : MonoBehaviour
{
    private enum AttackPhase
    {
        Idle,
        Windup,
        Active,
        Recovery
    }

    [Header("2-Slot Modular Loadout (Decision 003)")]
    [Tooltip("Slot 1 MUST be a Melee weapon or a Two-Handed Heavy weapon (prevents firearm-only softlocks).")]
    [SerializeField] private WeaponData _slot1Weapon;
    [Tooltip("Slot 2 holds a Firearm or an Off-Hand Melee weapon (ignored while Slot 1 is Two-Handed).")]
    [SerializeField] private WeaponData _slot2Weapon;

    [Header("Weapon Hardpoint Rig (Direct Child of Player, Scale 1,1,1)")]
    [SerializeField] private Transform _weaponPivot;
    [SerializeField] private MeleeHitbox _meleeHitbox;
    [SerializeField] private Transform _muzzlePoint;
    [SerializeField] private GameObject _barrelVisual;
    [SerializeField] private Projectile _defaultProjectilePrefab;

    [Header("Collision Layers")]
    [SerializeField] private LayerMask _enemyHurtboxLayers;
    [SerializeField] private LayerMask _environmentLayers;

    [Header("Input & Combat Feel")]
    [SerializeField] private float _attackBufferTime = 0.12f;
    [SerializeField] private float _swapBufferTime = 0.12f;
    [SerializeField] private float _swapCooldown = 0.12f;
    [SerializeField] private float _dryFireCooldown = 0.15f;
    [Range(0.2f, 0.9f)]
    [SerializeField] private float _verticalAimThreshold = 0.5f;
    [SerializeField] private bool _allowGroundDownwardAttack = false;
    [SerializeField] private bool _resetAirJumpsOnPogo = true;

    [Header("State Restrictions")]
    [SerializeField] private bool _allowAttackDuringDash = false;
    [SerializeField] private bool _allowAttackDuringWallSlide = false;

    [Header("Optional Juice (Cinemachine 3.x)")]
    [SerializeField] private CinemachineImpulseSource _impulseSource;
    [SerializeField] private float _meleeHitShakeForce = 0.18f;
    [SerializeField] private float _firearmShotShakeForce = 0.12f;

    // Runtime state
    private PlayerController _player;
    private PlayerInputHandler _input;
    private PlayerSensors _sensors;
    private PlayerResources _resources;
    private Health _health;
    private PlayerCombatActions _combatActions;

    private AttackPhase _phase = AttackPhase.Idle;
    private float _phaseTimer;
    private float _attackCooldownTimer;
    private float _swapCooldownTimer;

    private WeaponData _currentAttackWeapon;
    private AttackDirection _currentAttackDirection;
    private Vector2 _currentAttackVector;

    private bool _hasTriggeredHitstopThisSwing;
    private bool _hasTriggeredPogoThisSwing;
    private bool _hasTriggeredShakeThisSwing;

    public int ActiveSlot { get; private set; } = 0;   // 0 = Slot 1, 1 = Slot 2
    public int ActiveStance { get; private set; } = 0; // 0 or 1 when Slot 1 is Two-Handed
    public bool IsTwoHandedActive => _slot1Weapon != null && _slot1Weapon.IsTwoHanded;
    public WeaponData ActiveWeapon => (ActiveSlot == 0 || IsTwoHandedActive) ? _slot1Weapon : _slot2Weapon;
    public bool IsAttacking => _phase != AttackPhase.Idle;

    // Decoupled events for UI, Animation, and Audio
    public event Action<int, WeaponData> OnWeaponSwapped;
    public event Action<int, WeaponData> OnStanceChanged;
    public event Action<WeaponData, AttackDirection> OnAttackStarted;
    public event Action<DamageInfo> OnMeleeHit;
    public event Action OnPogoTriggered;
    public event Action<WeaponData> OnFirearmFired;
    public event Action<WeaponData> OnFirearmDryFire;

    private void Awake()
    {
        _player = GetComponent<PlayerController>();
        _input = GetComponent<PlayerInputHandler>();
        _sensors = GetComponent<PlayerSensors>();
        _resources = GetComponent<PlayerResources>();
        _health = GetComponent<Health>();
        _combatActions = GetComponent<PlayerCombatActions>();

        if (_slot1Weapon != null && _slot1Weapon.Category == WeaponCategory.Firearm)
        {
            Debug.LogWarning("[PlayerCombatController] Slot 1 cannot hold a Firearm (Decision 003). Clearing Slot 1.");
            _slot1Weapon = null;
        }
    }

    private void OnValidate()
    {
        if (_slot1Weapon != null && _slot1Weapon.Category == WeaponCategory.Firearm)
        {
            Debug.LogWarning("[PlayerCombatController] Slot 1 must be a Melee or Two-Handed Heavy weapon (no firearm-only builds).");
            _slot1Weapon = null;
        }
    }

    private void OnEnable()
    {
        _health.OnDied += CancelAttack;
    }

    private void OnDisable()
    {
        _health.OnDied -= CancelAttack;
        CancelAttack();
    }

    private void Start()
    {
        UpdateWeaponVisuals();
        OnWeaponSwapped?.Invoke(ActiveSlot, ActiveWeapon);
    }

    private void Update()
    {
        if (_health.IsDead)
            return;

        TickCooldowns();

        // Cancel active attack immediately if the player enters a restricted movement state (e.g., Dash)
        if (_phase != AttackPhase.Idle && !CanAttackInCurrentState())
        {
            CancelAttack();
        }

        if (_phase == AttackPhase.Idle)
        {
            HandleSwapInput();
            HandleAttackInput();
        }
        else
        {
            UpdateAttackPhase();
        }
    }

    // --- Public Loadout API ---

    public bool EquipSlot1(WeaponData weapon)
    {
        if (weapon != null && weapon.Category == WeaponCategory.Firearm)
        {
            Debug.LogWarning($"[PlayerCombatController] Rejected '{weapon.WeaponName}' for Slot 1: must be Melee or Two-Handed.");
            return false;
        }

        _slot1Weapon = weapon;
        if (_slot1Weapon != null && _slot1Weapon.IsTwoHanded)
        {
            ActiveSlot = 0;
            ActiveStance = 0;
        }

        UpdateWeaponVisuals();
        OnWeaponSwapped?.Invoke(ActiveSlot, ActiveWeapon);
        return true;
    }

    public void EquipSlot2(WeaponData weapon)
    {
        _slot2Weapon = weapon;
        if (ActiveSlot == 1 && _slot2Weapon == null)
        {
            ActiveSlot = 0;
        }

        UpdateWeaponVisuals();
        OnWeaponSwapped?.Invoke(ActiveSlot, ActiveWeapon);
    }

    public void CancelAttack()
    {
        if (_meleeHitbox != null)
        {
            _meleeHitbox.EndSwing();
        }

        _phase = AttackPhase.Idle;
        _phaseTimer = 0f;
        _currentAttackWeapon = null;
    }

    // --- Timers & Input Handling ---

    private void TickCooldowns()
    {
        if (_attackCooldownTimer > 0f)
        {
            _attackCooldownTimer = Mathf.Max(0f, _attackCooldownTimer - Time.deltaTime);
        }

        if (_swapCooldownTimer > 0f)
        {
            _swapCooldownTimer = Mathf.Max(0f, _swapCooldownTimer - Time.deltaTime);
        }
    }

    private void HandleSwapInput()
    {
        if (!_input.HasBufferedSwapWeapon(_swapBufferTime) || _swapCooldownTimer > 0f)
            return;

        _input.ConsumeSwapWeapon();
        PerformSwapOrStanceToggle();
    }

    private void PerformSwapOrStanceToggle()
    {
        if (_slot1Weapon == null)
            return;

        // Two-Handed weapons repurpose SwapWeapon to toggle combat stances (0 <-> 1)
        if (_slot1Weapon.IsTwoHanded)
        {
            ActiveStance = ActiveStance == 0 ? 1 : 0;
            _swapCooldownTimer = _swapCooldown;
            Debug.Log($"[PlayerCombatController] Two-Handed Stance toggled -> Stance {ActiveStance} ({_slot1Weapon.WeaponName})");
            OnStanceChanged?.Invoke(ActiveStance, _slot1Weapon);
            return;
        }

        if (_slot2Weapon == null)
            return;

        ActiveSlot = ActiveSlot == 0 ? 1 : 0;
        _swapCooldownTimer = _swapCooldown;

        UpdateWeaponVisuals();
        Debug.Log($"[PlayerCombatController] Swapped to Slot {ActiveSlot + 1}: {ActiveWeapon.WeaponName} ({ActiveWeapon.Category})");
        OnWeaponSwapped?.Invoke(ActiveSlot, ActiveWeapon);
    }

    private void HandleAttackInput()
    {
        if (!_input.HasBufferedAttack(_attackBufferTime) || _attackCooldownTimer > 0f)
            return;

        if (!CanAttackInCurrentState())
            return;

        WeaponData weapon = ActiveWeapon;
        if (weapon == null)
            return;

        _input.ConsumeAttack();

        // Fail fast with a clean dry-fire cue when Weapon Energy is too low for the firearm
        if (weapon.Category == WeaponCategory.Firearm && !_resources.HasWeaponEnergy(weapon.WeaponEnergyCost))
        {
            _attackCooldownTimer = _dryFireCooldown;
            Debug.Log($"[PlayerCombatController] Dry fire — need {weapon.WeaponEnergyCost:F0} Weapon Energy (have {_resources.CurrentWeaponEnergy:F0}).");
            OnFirearmDryFire?.Invoke(weapon);
            return;
        }

        StartAttack(weapon);
    }

    private bool CanAttackInCurrentState()
    {
        PlayerState currentState = _player.StateMachine.CurrentState;

        if (!_allowAttackDuringDash && currentState is PlayerDashState)
            return false;

        if (!_allowAttackDuringWallSlide && currentState is PlayerWallSlideState)
            return false;
        
        if (currentState is PlayerActionState)
            return false;
        
        if (_combatActions != null && _combatActions.BlocksWeaponAttacks)
            return false;

        return true;
    }

    // --- 4-Directional Aiming ---

    private AttackDirection ResolveAttackDirection()
    {
        Vector2 moveInput = _input.MoveInput;

        if (moveInput.y >= _verticalAimThreshold)
            return AttackDirection.Up;

        if (moveInput.y <= -_verticalAimThreshold && (_allowGroundDownwardAttack || !_sensors.IsGrounded))
            return AttackDirection.Down;

        return _player.FacingDirection >= 0 ? AttackDirection.Right : AttackDirection.Left;
    }

    private static Vector2 DirectionToVector(AttackDirection direction)
    {
        return direction switch
        {
            AttackDirection.Right => Vector2.right,
            AttackDirection.Left => Vector2.left,
            AttackDirection.Up => Vector2.up,
            AttackDirection.Down => Vector2.down,
            _ => Vector2.right
        };
    }

    private void OrientWeaponPivot(AttackDirection direction)
    {
        if (_weaponPivot == null)
            return;

        float angle = direction switch
        {
            AttackDirection.Right => 0f,
            AttackDirection.Left => 180f,
            AttackDirection.Up => 90f,
            AttackDirection.Down => -90f,
            _ => 0f
        };

        _weaponPivot.localRotation = Quaternion.Euler(0f, 0f, angle);
    }

    // --- Attack Lifecycle: Windup -> Active -> Recovery -> Idle ---

    private void StartAttack(WeaponData weapon)
    {
        _currentAttackWeapon = weapon;
        _currentAttackDirection = ResolveAttackDirection();
        _currentAttackVector = DirectionToVector(_currentAttackDirection);

        _hasTriggeredHitstopThisSwing = false;
        _hasTriggeredPogoThisSwing = false;
        _hasTriggeredShakeThisSwing = false;

	        // Lock pivot orientation for the entire attack so mid-swing inputs cannot teleport hitboxes
        OrientWeaponPivot(_currentAttackDirection);

        _phase = AttackPhase.Windup;
        _phaseTimer = Mathf.Max(0f, weapon.WindupDuration);
        OnAttackStarted?.Invoke(weapon, _currentAttackDirection);

        if (_phaseTimer <= 0f)
        {
            EnterActivePhase();
        }
    }

    private void UpdateAttackPhase()
    {
        _phaseTimer -= Time.deltaTime;
        if (_phaseTimer > 0f)
            return;

        switch (_phase)
        {
            case AttackPhase.Windup:
                EnterActivePhase();
                break;
	
            case AttackPhase.Active:
                EnterRecoveryPhase();
                break;

            case AttackPhase.Recovery:
                FinishAttack();
                break;
        }
    }

    private void EnterActivePhase()
    {
        _phase = AttackPhase.Active;
        _phaseTimer = Mathf.Max(0f, _currentAttackWeapon.ActiveDuration);

        if (_currentAttackWeapon.Category == WeaponCategory.Melee)
        {
            if (_meleeHitbox != null)
            {
                _meleeHitbox.BeginSwing(_currentAttackWeapon, _currentAttackVector, gameObject, HandleMeleeHit);
            }
        }
        else
        {
            FireProjectile(_currentAttackWeapon);
        }

        if (_phaseTimer <= 0f)
        {
            EnterRecoveryPhase();
        }
    }

    private void EnterRecoveryPhase()
    {
        if (_meleeHitbox != null)
        {
            _meleeHitbox.EndSwing();
        }

        _phase = AttackPhase.Recovery;
        _phaseTimer = Mathf.Max(0f, _currentAttackWeapon.RecoveryDuration);

        if (_phaseTimer <= 0f)
        {
            FinishAttack();
        }
    }

    private void FinishAttack()
    {
        if (_currentAttackWeapon != null)
        {
            _attackCooldownTimer = _currentAttackWeapon.Cooldown;
        }

        _currentAttackWeapon = null;
        _phase = AttackPhase.Idle;
        _phaseTimer = 0f;
    }

    // --- Melee Impact Callbacks (Kinetic Gain, Pogo, Hitstop, Shake) ---

    private void HandleMeleeHit(Hurtbox hurtbox, DamageInfo info)
    {
        if (_currentAttackWeapon == null)
            return;

        // Absorb Raw Kinetic Energy for every valid living target struck
        if (_currentAttackWeapon.KineticEnergyGainOnHit > 0f)
        {
            _resources.AddKineticEnergy(_currentAttackWeapon.KineticEnergyGainOnHit);
        }

        // Trigger downward pogo recoil at most once per swing
        if (!_hasTriggeredPogoThisSwing &&
            _currentAttackDirection == AttackDirection.Down &&
            _currentAttackWeapon.AllowDownwardPogo)
        {
            _hasTriggeredPogoThisSwing = true;
            _player.SetVelocityY(_currentAttackWeapon.PogoRecoilVelocity);

            if (_resetAirJumpsOnPogo)
            {
                _player.ResetAirJumps();
            }

            OnPogoTriggered?.Invoke();
        }

        // Trigger hitstop and camera shake at most once per swing (prevents stacked freezes on multi-hits)
        if (!_hasTriggeredHitstopThisSwing)
        {
            _hasTriggeredHitstopThisSwing = true;
            HitstopManager.Instance?.TriggerHitstop(_currentAttackWeapon.HitstopDuration);
        }

        if (!_hasTriggeredShakeThisSwing)
        {
            _hasTriggeredShakeThisSwing = true;
            TriggerCameraShake(_meleeHitShakeForce);
        }

        OnMeleeHit?.Invoke(info);
    }

    // --- Firearm Execution ---

    private void FireProjectile(WeaponData weapon)
    {
        // Spend Weapon Energy strictly when the shot fires (safe against windup cancellation)
        if (!_resources.TrySpendWeaponEnergy(weapon.WeaponEnergyCost))
        {
            OnFirearmDryFire?.Invoke(weapon);
            return;
        }

        Projectile prefab = weapon.ProjectilePrefab != null ? weapon.ProjectilePrefab : _defaultProjectilePrefab;
        if (prefab == null)
        {
	            Debug.LogWarning($"[PlayerCombatController] No Projectile prefab assigned for '{weapon.WeaponName}'!");
            return;
        }

        Vector2 spawnPosition = ResolveSafeMuzzlePosition();
        Projectile instance = Instantiate(prefab, spawnPosition, Quaternion.identity);

        DamageInfo damageInfo = new DamageInfo(
            damage: weapon.BaseDamage,
            fractureDamage: weapon.FractureDamage,
            knockbackDirection: _currentAttackVector,
            knockbackForce: weapon.KnockbackForce,
            hitPoint: spawnPosition,
            attacker: gameObject,
            canBeParried: false
        );

        instance.Initialize(
            damageInfo,
            _currentAttackVector,
            weapon.ProjectileSpeed,
            weapon.ProjectileLifetime,
            _enemyHurtboxLayers,
            _environmentLayers
        );

        TriggerCameraShake(_firearmShotShakeForce);
        OnFirearmFired?.Invoke(weapon);
    }

    private Vector2 ResolveSafeMuzzlePosition()
    {
        Vector2 origin = transform.position;
        Vector2 desiredMuzzle = _muzzlePoint != null
            ? (Vector2)_muzzlePoint.position
            : origin + _currentAttackVector * 0.9f;

        Vector2 toMuzzle = desiredMuzzle - origin;
        float distance = toMuzzle.magnitude;

        if (distance > 0.0001f)
        {
            // Prevent spawning bullets past a thin wall while standing flush against it
	            RaycastHit2D wallHit = Physics2D.Raycast(origin, toMuzzle / distance, distance, _environmentLayers);
            if (wallHit.collider != null)
            {
                return wallHit.point - (toMuzzle / distance) * 0.05f;
            }
        }

        return desiredMuzzle;
    }

    private void UpdateWeaponVisuals()
    {
        WeaponData active = ActiveWeapon;
        if (_barrelVisual != null)
        {
            _barrelVisual.SetActive(active != null && active.Category == WeaponCategory.Firearm);
        }

        if (_phase == AttackPhase.Idle && _weaponPivot != null)
        {
            AttackDirection restDir = _player.FacingDirection >= 0 ? AttackDirection.Right : AttackDirection.Left;
            OrientWeaponPivot(restDir);
        }
    }

    private void TriggerCameraShake(float force)
    {
        if (_impulseSource != null && force > 0f)
        {
            _impulseSource.GenerateImpulseWithForce(force);
        }
    }
}