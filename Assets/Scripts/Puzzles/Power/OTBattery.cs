using UnityEngine;

/// <summary>
/// Bateria nova para o O.T. O Rob apanha-a (E) e leva-a até ao O.T (OTBatterySocket).
/// Ao apanhar, a bateria esconde-se (fica "no bolso" de quem a apanhou).
/// O Collider tem de estar neste GameObject (o PlayerInteractor procura aqui).
/// </summary>
[RequireComponent(typeof(Collider))]
public class OTBattery : MonoBehaviour, IInteractable
{
    [Tooltip("Só estas personagens a podem apanhar. Vazio = qualquer uma.")]
    [SerializeField] private ControllableCharacter[] onlyFor;
    [SerializeField] private AudioClip pickupSound; // opcional

    public ControllableCharacter Carrier { get; private set; }

    public string Prompt => "E - Apanhar bateria";

    public bool CanInteract(GameObject interactor) => Carrier == null && IsAllowed(Who(interactor));

    public void Interact(GameObject interactor)
    {
        if (!CanInteract(interactor)) return;
        Carrier = Who(interactor);
        SfxPlayer.PlayAt(pickupSound, transform.position);
        gameObject.SetActive(false);
    }

    // Chamado pelo OTBatterySocket quando a bateria é colocada
    public void Consume() => Destroy(gameObject);

    public static ControllableCharacter Who(GameObject interactor) =>
        interactor != null ? interactor.GetComponentInParent<ControllableCharacter>() : null;

    private bool IsAllowed(ControllableCharacter who)
    {
        if (who == null) return false;
        return onlyFor == null || onlyFor.Length == 0 || System.Array.IndexOf(onlyFor, who) >= 0;
    }
}
