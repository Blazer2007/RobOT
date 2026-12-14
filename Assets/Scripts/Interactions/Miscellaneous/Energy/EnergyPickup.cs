using UnityEngine;

/// <summary>
/// Bateria de energia: ao tocar nela, o Rob ou o O.T recarregam. Pequena e grande são o mesmo script
/// com "amount" diferente (ex.: 20 e 50).
/// Anti-batota: ao reiniciar (B, morte, reset de puzzle) a bateria volta ao mapa e TIRA a energia que deu,
/// por isso não se pode apanhar uma bateria, reiniciar e levar a energia de borla.
/// Pôr dentro da sala (filho do ResetLevelManager) para ser reposta com ela.
/// </summary>
[RequireComponent(typeof(Collider))]
public class EnergyPickup : MonoBehaviour, IResetlable
{
    [SerializeField][Min(0f)] private float amount = 20f;
    [SerializeField] private bool onlyIfNotFull = true; // com a energia cheia, não a gasta
    [SerializeField] private float spinSpeed = 90f;     // graus por segundo (0 = parada)

    private Collider trigger;
    private Renderer[] renderers;
    private IEnergySupply grantedTo;
    private float granted;

    public bool IsCollected { get; private set; }
    public float Amount => amount;

    private void Reset() => GetComponent<Collider>().isTrigger = true;

    private void Awake()
    {
        trigger = GetComponent<Collider>();
        renderers = GetComponentsInChildren<Renderer>(true);
    }

    private void Update()
    {
        if (!IsCollected && spinSpeed != 0f) transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (IsCollected) return;

        Rigidbody body = other.attachedRigidbody;
        if (body == null || !body.TryGetComponent(out ControllableCharacter _)) return;

        IEnergySupply supply = EnergyLocator.For(body.gameObject);
        if (supply == null || (onlyIfNotFull && supply.IsFull)) return;

        granted = supply.Add(amount);
        grantedTo = supply;
        SetCollected(true);
    }

    // Desaparece só o visual e o trigger: o script fica ativo para o ResetLevelManager o encontrar
    public void ResetState()
    {
        if (!IsCollected) return;

        grantedTo?.Remove(granted); // a bateria volta, por isso leva a energia que deu
        grantedTo = null;
        granted = 0f;
        SetCollected(false);
    }

    private void SetCollected(bool collected)
    {
        IsCollected = collected;
        trigger.enabled = !collected;
        foreach (Renderer r in renderers) r.enabled = !collected;
    }
}
