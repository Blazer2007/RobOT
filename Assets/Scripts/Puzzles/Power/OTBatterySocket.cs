using System;
using UnityEngine;

/// <summary>
/// Vai no O.T (no mesmo GameObject que o Collider dele, para o PlayerInteractor o encontrar).
/// Quem traz a bateria (OTBattery) e carrega E com o O.T à frente liga-o outra vez.
/// NÃO pode estar na lista enableOnPowerUp do RobotPowerUp (senão desligava-se com o O.T).
/// Só religa o O.T: a energia do laboratório (LabPower) não muda.
/// É uma IActivationSource (ativa depois de a bateria ser colocada): ex.: abrir a porta da sala do quadro.
/// </summary>
public class OTBatterySocket : MonoBehaviour, IInteractable, IActivationSource
{
    [SerializeField] private RobotPowerUp ot;     // vazio = o deste objeto
    [SerializeField] private OTBattery battery;
    [SerializeField] private AudioClip insertSound; // opcional

    public string Prompt => "E - Colocar bateria";
    public bool IsActive { get; private set; }
    public event Action<bool> ActivationChanged;

    private void Awake()
    {
        if (ot == null) ot = GetComponentInParent<RobotPowerUp>();
        if (ot == null) Debug.LogError($"{name}: OTBatterySocket sem RobotPowerUp.", this);
    }

    public bool CanInteract(GameObject interactor) =>
        ot != null && !ot.IsPowered && battery != null && battery.Carrier != null
        && battery.Carrier == OTBattery.Who(interactor);

    public void Interact(GameObject interactor)
    {
        if (!CanInteract(interactor)) return;
        SfxPlayer.PlayAt(insertSound, transform.position);
        battery.Consume();
        battery = null;
        ot.PowerOn();
        IsActive = true;
        ActivationChanged?.Invoke(true);
    }
}
