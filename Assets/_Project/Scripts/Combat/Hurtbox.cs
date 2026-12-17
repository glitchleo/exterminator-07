using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class NewMonoBehaviourScript : MonoBehaviour
{
    private Collider2D _collider;
    public IDamageable Owner { get; private set; }

    private void Awake()
    {
        _collider = GetComponent<Collider2D>();
        _collider.isTrigger = true;
        Owner = GetComponentInParent<IDamageable>();
    }

    private void OnValidate()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col != null)
        {
            col.isTrigger = true;
        }
    }

    public void ReceiveHit(DamageInfo info)
    {
        if (Owner != null && !Owner.IsDead)
        {
            Owner.TakeDamage(info);
        }
    }
    
}
