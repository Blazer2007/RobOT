using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Ventoinha: empurra os objetos que estão dentro do trigger na direção para onde olha.
/// - É um IActivatable: pode ser ligada/desligada por requisitos (RequirementActivator) ou por
///   ações (SetActivatablesAction), sem que a ventoinha saiba quem a controla.
/// - A lei da força (diminui com a distância) está em FanForceModel, lógica pura e testada.
/// - Cada corpo recebe a força uma só vez por passo de física, mesmo com vários colliders.
/// </summary>
public class FanPropelling : MonoBehaviour, IActivatable
{
    [SerializeField][Range(0, 100)] private float force = 10f;               // força aplicada junto à ventoinha
    [SerializeField][Range(0, 1)] private float forceOverDistance = 0.1f;    // força perdida por unidade de distância
    [SerializeField] private LayerMask affectedLayers = ~0;                  // layers afetadas
    [SerializeField] private bool startOn = true;

    // Rigidbody -> número de colliders desse corpo dentro do trigger
    private readonly Dictionary<Rigidbody, int> bodies = new Dictionary<Rigidbody, int>();
    private readonly List<Rigidbody> stale = new List<Rigidbody>();

    public bool IsOn { get; private set; }

    private void Awake() => IsOn = startOn;

    public void SetOn(bool on) => IsOn = on;

    private void OnTriggerEnter(Collider other)
    {
        Rigidbody rb = other.attachedRigidbody;
        if (rb == null || (affectedLayers.value & (1 << other.gameObject.layer)) == 0) return;

        bodies[rb] = bodies.TryGetValue(rb, out int count) ? count + 1 : 1;
    }

    private void OnTriggerExit(Collider other)
    {
        Rigidbody rb = other.attachedRigidbody;
        if (rb == null || !bodies.TryGetValue(rb, out int count)) return;

        if (count <= 1) bodies.Remove(rb);
        else bodies[rb] = count - 1;
    }

    private void FixedUpdate()
    {
        if (!IsOn) return;

        stale.Clear();

        foreach (KeyValuePair<Rigidbody, int> pair in bodies)
        {
            Rigidbody rb = pair.Key;

            if (rb == null || !rb.gameObject.activeInHierarchy)
            {
                stale.Add(rb);
                continue;
            }

            if (rb.isKinematic) continue;

            float distance = Vector3.Distance(transform.position, rb.position);
            float applied = FanForceModel.ForceAtDistance(force, forceOverDistance, distance);
            rb.AddForce(transform.forward * applied, ForceMode.Force);
        }

        foreach (Rigidbody rb in stale) bodies.Remove(rb);
    }
}