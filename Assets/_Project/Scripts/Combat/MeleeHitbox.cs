using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class MeleeHitbox : MonoBehaviour
{
    [Header("Graybox Visual (Optional)")]
    [SerializeField] private GameObject _slashVisual;
    [SerializeField] private SpriteRenderer _slashSpriteRenderer;

    private BoxCollider2D _boxCollider;
    private readonly HashSet<IDamageable> _hitTargetsThisSwing = new HashSet<IDamageable>();

    private bool _isActive;
    private WeaponData _currentWeapon;
    private Vector2 _attackDirectionVector;
    private GameObject _attacker;
    private Action<Hurtbox, DamageInfo> _onValidHit;

    private void Awake()
    {
        _boxCollider = GetComponent<BoxCollider2D>();
        _boxCollider.isTrigger = true;
        _boxCollider.enabled = false;

        if (_slashVisual != null)
        {
            _slashVisual.SetActive(false);
        }
    }

    private void OnValidate()
    {
        BoxCollider2D col = GetComponent<BoxCollider2D>();
        if (col != null)
        {
            col.isTrigger = true;
        }
    }

    public void BeginSwing(
        WeaponData weapon,
        Vector2 attackDirectionVector,
        GameObject attacker,
        Action<Hurtbox, DamageInfo> onValidHit)
    {
        if (weapon == null)
            return;

        _currentWeapon = weapon;
        _attackDirectionVector = attackDirectionVector.normalized;
        _attacker = attacker;
        _onValidHit = onValidHit;
        _hitTargetsThisSwing.Clear();

        // Position and size strictly along local +X so parent WeaponPivot rotation aims all 4 directions
        transform.localPosition = weapon.MeleeHitboxOffset;
        _boxCollider.size = weapon.MeleeHitboxSize;
        _boxCollider.offset = Vector2.zero;

        if (_slashVisual != null)
        {
            _slashVisual.transform.localPosition = Vector3.zero;
            _slashVisual.transform.localScale = new Vector3(weapon.MeleeHitboxSize.x, weapon.MeleeHitboxSize.y, 1f);
            _slashVisual.SetActive(true);
        }

        _isActive = true;
        _boxCollider.enabled = true;
    }

    public void EndSwing()
    {
        _isActive = false;
        _boxCollider.enabled = false;
        _hitTargetsThisSwing.Clear();
        _onValidHit = null;

        if (_slashVisual != null)
        {
            _slashVisual.SetActive(false);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryProcessHit(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TryProcessHit(other);
    }

    private void TryProcessHit(Collider2D other)
    {
        if (!_isActive || _currentWeapon == null)
            return;

        if (!other.TryGetComponent(out Hurtbox hurtbox) || hurtbox.Owner == null || hurtbox.Owner.IsDead)
            return;

        // Guarantee at most one hit per IDamageable per swing
        if (!_hitTargetsThisSwing.Add(hurtbox.Owner))
            return;

        Vector2 hitPoint = other.ClosestPoint(transform.position);
        DamageInfo info = new DamageInfo(
            damage: _currentWeapon.BaseDamage,
            fractureDamage: _currentWeapon.FractureDamage,
            knockbackDirection: _attackDirectionVector,
            knockbackForce: _currentWeapon.KnockbackForce,
            hitPoint: hitPoint,
            attacker: _attacker,
            canBeParried: false
        );

        hurtbox.ReceiveHit(info);
        _onValidHit?.Invoke(hurtbox, info);
    }
}