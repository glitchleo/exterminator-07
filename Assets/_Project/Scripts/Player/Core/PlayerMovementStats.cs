using UnityEngine;

[CreateAssetMenu(fileName = "NewMovementStats", menuName = "Player/Movement Stats")]
public class PlayerMovementStats : ScriptableObject
{
    [Header("Horizontal Movement")]
    public float WalkSpeed = 8f;
    public float SprintSpeed = 13f;
    public float GroundAcceleration = 70f;
    public float GroundDeceleration = 85f;
}