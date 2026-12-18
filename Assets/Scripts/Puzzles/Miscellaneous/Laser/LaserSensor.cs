using System;
using UnityEngine;

/// <summary>
/// Deteta quem atravessa o feixe do LaserBeam (uma só verificação por passo de física, ao longo
/// de todo o feixe). É um IActivationSource: ativo enquanto algo das layers escolhidas o atravessa.
/// Por isso serve de requisito (ActivationRequirement), de gatilho de ações (ActivationTrigger) ou ambos.
/// Também sabe QUEM o atravessou (IInstigatorProvider), preferindo personagens a objetos.
/// </summary>
public class LaserSensor : MonoBehaviour, IActivationSource, IInstigatorProvider
{
    // Layers que ativam o sensor (ex.: Rob, OT, Materials, DetectedByLaser). Por defeito, nenhuma.
    [SerializeField] private LayerMask triggerMask;

    private readonly Collider[] hits = new Collider[8];
    private ILaserBeam beam;

    public bool IsActive { get; private set; }
    public GameObject LastInstigator { get; private set; }

    public event Action<bool> ActivationChanged;

    private void Awake()
    {
        beam = GetComponent<ILaserBeam>();
        if (beam == null) Debug.LogError($"{name}: precisa de um componente que implemente ILaserBeam (LaserBeam ou RayLaserBeam).", this);
    }

    private void FixedUpdate()
    {
        if (beam == null) return;

        GameObject instigator = beam.IsOn ? FindInstigator() : null;
        bool active = instigator != null;

        if (active) LastInstigator = instigator;
        if (active == IsActive) return;

        IsActive = active;
        ActivationChanged?.Invoke(active);
    }

    private GameObject FindInstigator()
    {
        int count = Physics.OverlapCapsuleNonAlloc(
            beam.StartPoint, beam.EndPoint, beam.DetectionRadius,
            hits, triggerMask, QueryTriggerInteraction.Ignore);

        GameObject first = null;

        for (int i = 0; i < count; i++)
        {
            Rigidbody rb = hits[i].attachedRigidbody;
            GameObject candidate = rb != null ? rb.gameObject : hits[i].gameObject;

            ILaserProtection protection = candidate.GetComponentInChildren<ILaserProtection>();
            if (protection != null && protection.isProtected) continue;

            if (candidate.TryGetComponent<IControllable>(out _)) return candidate; // as personagens têm prioridade
            if (first == null) first = candidate;
        }

        return first;
    }
}