using System;
using UnityEngine;

/// <summary>
/// Checkpoint reutilizável: arrasta o prefab para o mapa, ajusta a caixa e já está.
/// Quando o Rob ou o O.T entram na caixa (trigger), passa a ser aqui que reaparecem.
/// - Cada checkpoint só se ativa UMA vez: voltar atrás no mapa não faz recuar o checkpoint.
/// - Pontos de spawn: filhos "SpawnRob" e "SpawnOT". Se o SpawnOT estiver vazio, o O.T não é
///   mudado de sítio (útil antes de ele ser ligado).
/// - IActivationSource: IsActive = é o checkpoint atual. Assim um ActivationSound, uma luz, etc.
///   reagem sem este script saber que existem.
/// Quem decide qual é o checkpoint atual é o CheckpointManager (um no mapa).
/// </summary>
[RequireComponent(typeof(Collider))]
public class Checkpoint : MonoBehaviour, IActivationSource
{
    [SerializeField] private Transform spawnRob;
    [SerializeField] private Transform spawnOT;   // opcional
    [Tooltip("Vazio = procura o CheckpointManager do mapa.")]
    [SerializeField] private CheckpointManager manager;

    public Transform SpawnRob => spawnRob != null ? spawnRob : transform;
    public Transform SpawnOT => spawnOT;
    public bool WasReached { get; private set; } // já foi ativado alguma vez
    public bool IsActive { get; private set; }   // é o checkpoint atual
    public event Action<bool> ActivationChanged;

    // Ao adicionar o componente, o collider passa logo a trigger
    private void Reset() => GetComponent<Collider>().isTrigger = true;

    private void Awake()
    {
        if (manager == null) manager = FindFirstObjectByType<CheckpointManager>();
        if (manager == null)
            Debug.LogWarning($"{name}: não há CheckpointManager no mapa.", this);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (WasReached || manager == null) return;

        Rigidbody rb = other.attachedRigidbody;
        if (rb == null || !rb.TryGetComponent(out ControllableCharacter _)) return; // só personagens

        WasReached = true;
        manager.SetCurrent(this);
    }

    // Chamado pelo CheckpointManager
    public void SetActive(bool active)
    {
        if (active == IsActive) return;
        IsActive = active;
        ActivationChanged?.Invoke(active);
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = IsActive ? Color.green : new Color(0f, 1f, 0.5f, 0.5f);
        if (TryGetComponent(out BoxCollider box))
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(box.center, box.size);
            Gizmos.matrix = Matrix4x4.identity;
        }
        DrawSpawn(spawnRob, Color.cyan);
        DrawSpawn(spawnOT, Color.yellow);
    }

    private static void DrawSpawn(Transform spawn, Color color)
    {
        if (spawn == null) return;
        Gizmos.color = color;
        Gizmos.DrawWireSphere(spawn.position, 0.3f);
        Gizmos.DrawLine(spawn.position, spawn.position + spawn.forward * 0.8f); // para onde fica virado
    }
}
