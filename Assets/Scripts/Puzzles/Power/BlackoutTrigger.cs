using System;
using UnityEngine;

/// <summary>
/// O apagão: na primeira vez que o módulo (a lanterna) é apanhado, desliga a energia do laboratório
/// e a bateria do O.T, e toca os sons (apagão + porta a abrir ao longe).
/// É uma IActivationSource (fica ativa depois do apagão): a porta do corredor abre com um
/// ActivationRequirement a apontar para aqui.
/// Não é IResetlable de propósito: renascer não desfaz o apagão. Só acontece uma vez.
/// </summary>
public class BlackoutTrigger : MonoBehaviour, IActivationSource
{
    [SerializeField] private ModulePickup pickup;      // a lanterna
    [SerializeField] private LabPower power;
    [SerializeField] private RobotPowerUp ot;          // vazio = o O.T não desliga
    [SerializeField] private AudioClip blackoutSound;  // opcional
    [SerializeField] private AudioClip distantDoorSound; // opcional
    [SerializeField] private Transform distantDoorSoundPoint; // onde se ouve a porta (vazio = aqui)

    public bool IsActive { get; private set; }
    public event Action<bool> ActivationChanged;

    private void Awake()
    {
        if (power == null) power = FindFirstObjectByType<LabPower>();
        if (pickup == null) Debug.LogError($"{name}: falta o ModulePickup da lanterna.", this);
    }

    private void OnEnable()
    {
        if (pickup != null) pickup.PickedUp += Trigger;
    }

    private void OnDisable()
    {
        if (pickup != null) pickup.PickedUp -= Trigger;
    }

    public void Trigger()
    {
        if (IsActive) return; // largar e voltar a apanhar não repete o apagão
        IsActive = true;

        if (power != null) power.SetPowered(false);
        if (ot != null) ot.PowerOff();

        SfxPlayer.PlayAt(blackoutSound, transform.position, 1f, 1f, 40f);
        // A porta ao longe é um susto (não é de ninguém): com eco
        if (distantDoorSound != null)
        {
            Vector3 at = distantDoorSoundPoint != null ? distantDoorSoundPoint.position : transform.position;
            SfxPlayer.PlayAt(distantDoorSound, at, 1f, 1f, 60f, echo: true);
        }

        ActivationChanged?.Invoke(true);
    }
}
