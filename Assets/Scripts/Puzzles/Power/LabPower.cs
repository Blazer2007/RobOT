using System;
using UnityEngine;

/// <summary>
/// Energia do laboratório (luzes, música, elevadores). Uma só por nível.
/// É uma IActivationSource: ActivationRequirement, LabPowerLights, LabPowerAudio ouvem-na.
/// NÃO é IResetlable de propósito: morrer/renascer não traz a luz de volta.
/// A bateria do O.T é outra coisa (RobotPowerUp): ligar o O.T não mexe aqui.
/// </summary>
public class LabPower : MonoBehaviour, IActivationSource
{
    [SerializeField] private bool startPowered = true;

    public bool IsActive { get; private set; }
    public event Action<bool> ActivationChanged;

    private void Awake() => IsActive = startPowered;

    public void SetPowered(bool on)
    {
        if (on == IsActive) return;
        IsActive = on;
        ActivationChanged?.Invoke(on);
    }
}
