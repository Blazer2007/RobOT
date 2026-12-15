using UnityEngine;
/// <summary>
/// O módulo como objeto físico no mundo. É o MESMO objeto desde a sala até ao inventário:
/// apanhar = esconder, largar = reaparecer no chão. Por isso o inventário guarda o
/// próprio ModulePickup (implementa IModuleInfo) e o reset sabe sempre qual é o original.
/// O Collider tem de estar neste mesmo GameObject (o PlayerInteractor procura aqui).
/// </summary>
[RequireComponent(typeof(Rigidbody), typeof(Collider))]
public class ModulePickup : MonoBehaviour, IInteractable, IModuleInfo, IResetlable
{
    [SerializeField] private ModuleData data;
    [SerializeField] private Vector3 fallLimitY = new Vector3(0, -20, 0); // abaixo disto volta ao sítio original
    [Tooltip("Só estas personagens o podem apanhar. Vazio = qualquer uma.")]
    [SerializeField] private ControllableCharacter[] onlyFor; // Caso seja vazio, qualquer personagem pode apanhar. Caso contrário, só as listadas podem.

    private Rigidbody body;
    private Vector3 initialPosition;
    private Quaternion initialRotation;

    public ModuleData Data => data;
    public bool IsHeld { get; private set; }
    public event System.Action PickedUp; // alguém o apanhou (ex.: a lanterna dispara o apagão)

    // IModuleInfo (delegado nos dados)
    public string ModuleName => data.ModuleName;
    public ModuleSlotType SlotType => data.SlotType;
    public float Mass => data.Mass;

    // IInteractable
    public string Prompt => $"E - Apanhar {data.ModuleName}";

    public bool CanInteract(GameObject interactor) =>
        !IsHeld && interactor.TryGetComponent<ModuleController>(out _) && IsAllowed(interactor);

    private bool IsAllowed(GameObject interactor)
    {
        if (onlyFor == null || onlyFor.Length == 0) return true;
        ControllableCharacter who = interactor.GetComponentInParent<ControllableCharacter>();
        return who != null && System.Array.IndexOf(onlyFor, who) >= 0;
    }

    public void Interact(GameObject interactor)
    {
        if (IsAllowed(interactor) && interactor.TryGetComponent<ModuleController>(out var controller))
            controller.TryPickup(this);
    }

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        initialPosition = transform.position;
        initialRotation = transform.rotation;
    }

    private void FixedUpdate()
    {
        if (!IsHeld && transform.position.y < initialPosition.y + fallLimitY.y)
            ReturnToOrigin();
    }

    // Chamado pelo ModuleController
    public void OnPickedUp()
    {
        IsHeld = true;
        StopMoving();
        gameObject.SetActive(false);
        PickedUp?.Invoke();
    }

    public void DropAt(Vector3 position, Quaternion rotation)
    {
        initialPosition.y = position.y;
        IsHeld = false;
        gameObject.SetActive(true);
        transform.SetPositionAndRotation(position, rotation);
        body.position = position;
        body.rotation = rotation;
        StopMoving();
        Physics.SyncTransforms();
    }

    // Atirar: igual a largar, mas já com velocidade (ver ModuleThrower)
    public void Throw(Vector3 position, Quaternion rotation, Vector3 velocity)
    {
        DropAt(position, rotation);
        if (!body.isKinematic) body.linearVelocity = velocity;
    }

    // Reiniciar sala: volta ao sítio original, MAS só se estiver no chão.
    // Se alguém o tem no inventário, mantém-se (o inventário não é reposto).
    public void ResetState()
    {
        if (IsHeld) return;
        ReturnToOrigin();
    }

    private void ReturnToOrigin() => DropAt(initialPosition, initialRotation);

    private void StopMoving()
    {
        if (body.isKinematic) return;
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
    }
}