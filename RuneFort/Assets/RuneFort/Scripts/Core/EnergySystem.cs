using System;
using UnityEngine;

[Serializable]
public class EnergySystem
{
    public float maxEnergy = 10f;
    public float startEnergy = 5f;
    public float baseRegenPerSecond = 0.5f;

    public float CurrentEnergy { get; private set; }
    public int CurrentEnergyInt => Mathf.FloorToInt(CurrentEnergy + 0.0001f);
    public bool IsDoubleEnergy { get; private set; }

    public void Initialize()
    {
        CurrentEnergy = Mathf.Clamp(startEnergy, 0f, maxEnergy);
        IsDoubleEnergy = false;
    }

    public void Tick(float deltaTime, bool doubleSpeed)
    {
        IsDoubleEnergy = doubleSpeed;
        float rate = baseRegenPerSecond * (doubleSpeed ? 2f : 1f);
        CurrentEnergy = Mathf.Min(maxEnergy, CurrentEnergy + rate * deltaTime);
    }

    public bool CanAfford(int cost)
    {
        return CurrentEnergy + 0.0001f >= cost;
    }

    public bool TrySpend(int cost)
    {
        if (!CanAfford(cost)) return false;
        CurrentEnergy = Mathf.Max(0f, CurrentEnergy - cost);
        return true;
    }
}
