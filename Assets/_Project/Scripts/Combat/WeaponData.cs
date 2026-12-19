using UnityEngine;

public enum WeaponCategory
{
    Melee,
    Firearm
}

[CreateAssetMenu(fileName = "newWeaponData", menuName = "Combat/Weapon Data")]
public class WeaponData : ScriptableObject
{
    [Header("Identity & Slot Rules")]
    public string WeaponName = "Standard Exterminator Blade";
    public WeaponCategory Category = WeaponCategory.Melee;
    [Tooltip("If true, this weapon occupies both Slot 1 and Slot 2 (e.g., Heavy Scythe or Broadsword).")]
    public bool IsTwoHanded = false;

    [Header("Damage & Impact")]
    public float BaseDamage = 18f;
    public float FractureDamage = 10f;
    public float KnockbackForce = 7f;
    [Range(0f, 0.15f)]
    public float HitstopDuration = 0.045f;

    [Header("Attack Timing (Seconds)")]
    public float WindupDuration = 0.05f;
    public float ActiveDuration = 0.10f;
    public float RecoveryDuration = 0.14f;
    public float Cooldown = 0.08f;

    [Header("Resource Economy")]
    [Tooltip("Raw Kinetic Energy absorbed by #7 when landing a melee hit.")]
    public float KineticEnergyGainOnHit = 14f;
    [Tooltip("Weapon Energy consumed per firearm shot.")]
    public float WeaponEnergyCost = 0f;

    [Header("Melee Hitbox Geometry (Used when Category == Melee)")]
    public Vector2 MeleeHitboxSize = new Vector2(2.0f, 1.3f);
    public Vector2 MeleeHitboxOffset = new Vector2(1.25f, 0f);
    public bool AllowDownwardPogo = true;
    public float PogoRecoilVelocity = 15f;

    [Header("Firearm Ballistics (Used when Category == Firearm)")]
    public Projectile ProjectilePrefab;
    public float ProjectileSpeed = 28f;
    public float ProjectileLifetime = 1.2f;

    
}
