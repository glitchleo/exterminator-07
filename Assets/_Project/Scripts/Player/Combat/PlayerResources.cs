using UnityEngine;
using System;

[RequireComponent(typeof(Health))]
public class PlayerResources : MonoBehaviour
{
    [Header("Repair Core")]
    [SerializeField] private int _maxRepairCores = 3;
    [SerializeField] private float _healAmountPerCore = 45f;

    [Header("Raw Kinetic Energy")]
    [SerializeField] private float _maxKineticEnergy = 100f;

    [Header("Weapon Energy")]
    [SerializeField] private float _maxWeaponEnergy = 100f;

    [Header("Kinetic-to-Weapon Convertor Defaults")]
    [SerializeField] private float _conversionKineticCost = 25f;
    [SerializeField] private float _conversionWeaponGain = 45f;

    private Health _health;

    public int MaxRepairCores => _maxRepairCores;
    public int CurrentRepairCores { get; private set; }
    public float HealAmountPerCore => _healAmountPerCore;

    public float MaxKineticEnergy => _maxKineticEnergy;
    public float CurrentKineticEnergy { get; private set; }
    public float KineticNormalized => _maxKineticEnergy > 0f ? CurrentKineticEnergy / _maxKineticEnergy: 0f;

    public float MaxWeaponEnergy => _maxWeaponEnergy;
    public float CurrentWeaponEnergy { get; private set; }
    public float WeaponNormalized => _maxWeaponEnergy > 0f ? CurrentWeaponEnergy / _maxWeaponEnergy : 0f;

    public bool CanUseRepairCore =>
        CurrentRepairCores > 0 &&
        !_health.IsDead &&
        _health.CurrentHealth < _health.MaxHealth;

    public bool CanConvertKineticToWeapon =>
        CurrentKineticEnergy >= _conversionKineticCost &&
        CurrentWeaponEnergy < _maxWeaponEnergy;

    public event Action<int, int> OnRepairCoresChanged;
    public event Action<float, float> OnKineticEnergyChanged;
    public event Action<float, float> OnWeaponEnergyChanged;

    private void Awake()
    {
        _health = GetComponent<Health>();

        CurrentRepairCores = _maxRepairCores;
        CurrentKineticEnergy = 0f;
        CurrentWeaponEnergy = _maxWeaponEnergy;
    }

    public bool TryConsumeRepairCore()
    {
        if (!CanUseRepairCore)
        {
            return false;
        }
        CurrentRepairCores--;
        _health.Heal(_healAmountPerCore);
        OnRepairCoresChanged?.Invoke(CurrentRepairCores, _maxRepairCores);
        return true;
    }

    public void AddKineticEnergy(float amount)
    {
        if (amount <= 0f)
        {
            return;
        }

        CurrentKineticEnergy = Mathf.Min(_maxKineticEnergy, CurrentKineticEnergy + amount);
        OnKineticEnergyChanged?.Invoke(CurrentKineticEnergy, _maxKineticEnergy);
    }

    public bool HasKineticEnergy(float amount) => CurrentKineticEnergy >= amount;

    public bool TrySpendKineticEnergy(float amount)
    {
        if (amount <= 0f)
        {
            return true;
        }
        if (CurrentKineticEnergy < amount)
        {
            return false;
        }

        CurrentKineticEnergy -= amount;
        OnKineticEnergyChanged?.Invoke(CurrentKineticEnergy, _maxKineticEnergy);
        return true;
    }

    public bool HasWeaponEnergy(float amount) => CurrentWeaponEnergy >= amount;

    public bool TrySpendWeaponEnergy(float amount)
    {
        if (amount <= 0f)
        {
            return true;
        }
        if (CurrentWeaponEnergy < amount)
        {
            return false;
        }
        CurrentWeaponEnergy -= amount;
        OnWeaponEnergyChanged?.Invoke(CurrentWeaponEnergy, _maxWeaponEnergy);
        return true;
    }

    public void AddWeaponEnergy(float amount)
    {
        if (amount <= 0f)
        {
            return;
        }

        CurrentWeaponEnergy = Mathf.Min(_maxWeaponEnergy, CurrentWeaponEnergy + amount);
        OnWeaponEnergyChanged?.Invoke(CurrentWeaponEnergy, _maxWeaponEnergy);
    }

    public bool TryConvertKineticToWeaponEnergy()
    {
        if (!CanConvertKineticToWeapon)
        {
            return false;
        }

        CurrentKineticEnergy -= _conversionKineticCost;
        CurrentWeaponEnergy = Mathf.Min(_maxWeaponEnergy, CurrentWeaponEnergy + _conversionWeaponGain);

        OnKineticEnergyChanged?.Invoke(CurrentKineticEnergy, _maxKineticEnergy);
        OnWeaponEnergyChanged?.Invoke(CurrentWeaponEnergy, _maxWeaponEnergy);
        return true;
    }

    public void RestoreAllAtCheckpoint()
    {
        _health.RestoreFullHealth();
        CurrentWeaponEnergy = _maxWeaponEnergy;
        CurrentRepairCores = _maxRepairCores;

        OnWeaponEnergyChanged?.Invoke(CurrentWeaponEnergy, _maxWeaponEnergy);
        OnRepairCoresChanged?.Invoke(CurrentRepairCores, _maxRepairCores);
    }
}
