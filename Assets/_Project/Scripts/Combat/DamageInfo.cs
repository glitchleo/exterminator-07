using UnityEngine;

[System.Serializable]
public struct DamageInfo
{
    public float Damage;
    public float FractureDamage;
    public Vector2 KnockbackDirection;
    public float KnockbackForce;
    public Vector2 HitPoint;
    public GameObject Attacker;
    public bool CanBeParried;

    public DamageInfo(
        float damage,
        float fractureDamage,
        Vector2 knockbackDirection,
        float knockbackForce,
        Vector2 hitPoint,
        GameObject attacker,
        bool canBeParried = true)
    {
        Damage = damage;
        FractureDamage = fractureDamage;
        KnockbackDirection = knockbackDirection.sqrMagnitude > 0.0001f
            ? knockbackDirection.normalized
            : Vector2.zero;
        KnockbackForce = knockbackForce;
        HitPoint = hitPoint;
        Attacker = attacker;
        CanBeParried = canBeParried;
    }
}