using System;

/// <summary>
/// Barra de energia em lógica pura (sem Unity, testável em EditMode).
/// O valor é sempre calculado aqui; a barra do HUD, os módulos e as baterias só o leem ou pedem
/// para o alterar.
/// </summary>
public sealed class EnergyPool : IEnergySupply
{
    private const float Tolerance = 0.0001f;

    public float Max { get; }
    public float Current { get; private set; }
    public float Normalized => Max > 0f ? Current / Max : 0f;
    public bool IsEmpty => Current <= Tolerance;
    public bool IsFull => Current >= Max - Tolerance;

    public event Action<float, float> Changed;
    public event Action Depleted;
    public event Action Denied;

    // startingEnergy negativo = começa cheia
    public EnergyPool(float max, float startingEnergy = -1f)
    {
        Max = Math.Max(0.01f, max);
        Current = startingEnergy < 0f ? Max : Math.Min(startingEnergy, Max);
    }

    public bool CanAfford(float amount) => amount <= 0f || Current + Tolerance >= amount;

    public bool TrySpend(float amount)
    {
        if (amount <= 0f) return true;
        if (!CanAfford(amount)) return false;

        Set(Current - amount, raiseDepleted: true);
        return true;
    }

    public float Drain(float amount)
    {
        if (amount <= 0f) return 0f;

        float spent = Math.Min(amount, Current);
        Set(Current - spent, raiseDepleted: true);
        return spent;
    }

    public float Add(float amount)
    {
        if (amount <= 0f) return 0f;

        float added = Math.Min(amount, Max - Current);
        Set(Current + added, raiseDepleted: false);
        return added;
    }

    public float Remove(float amount)
    {
        if (amount <= 0f) return 0f;

        float removed = Math.Min(amount, Current);
        Set(Current - removed, raiseDepleted: false);
        return removed;
    }

    public void EnsureMinimum(float minimum)
    {
        float target = Math.Min(minimum, Max);
        if (Current < target) Set(target, raiseDepleted: false);
    }

    public void NotifyDenied() => Denied?.Invoke();

    private void Set(float value, bool raiseDepleted)
    {
        value = Math.Max(0f, Math.Min(value, Max));
        if (Math.Abs(value - Current) < 0.000001f) return;

        bool wasEmpty = IsEmpty;
        Current = value;
        Changed?.Invoke(Current, Max);

        if (raiseDepleted && !wasEmpty && IsEmpty) Depleted?.Invoke();
    }
}
