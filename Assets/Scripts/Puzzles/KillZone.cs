using UnityEngine;

// Zona de morte (ex.: fundo de um buraco). Se uma personagem (Rob ou O.T) entrar no trigger,
// "morre" e volta ao checkpoint atual (CheckpointManager), sem velocidade.
// Não precisa de configuração: basta pôr a caixa. O respawnPoint é só para casos especiais.
[RequireComponent(typeof(Collider))]
public class KillZone : MonoBehaviour
{
    [Tooltip("Opcional: força um ponto de respawn fixo em vez do checkpoint atual.")]
    [SerializeField] private Transform respawnPoint;

    private CheckpointManager checkpoints;

    // Ao adicionar o componente, o collider passa logo a trigger
    private void Reset() => GetComponent<Collider>().isTrigger = true;

    private void Awake() => checkpoints = FindFirstObjectByType<CheckpointManager>();

    private void OnTriggerEnter(Collider other)
    {
        Rigidbody rb = other.attachedRigidbody;
        if (rb == null) return;

        // Só personagens (as portas e plataformas também têm ResettableTransform)
        if (!rb.TryGetComponent(out ControllableCharacter _)) return;
        if (!rb.TryGetComponent(out ResettableTransform resettable)) return;

        if (respawnPoint != null)
            resettable.MoveTo(respawnPoint.position, respawnPoint.rotation);
        else if (checkpoints == null || !checkpoints.Respawn(resettable))
        {
            Debug.LogWarning($"{name}: sem CheckpointManager nem respawnPoint, {rb.name} não voltou.", this);
            return;
        }

        Debug.Log($"{rb.name} caiu e voltou ao checkpoint.", this);
    }
}
