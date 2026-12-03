using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Mede a massa (Rigidbody.mass) de tudo o que está dentro do trigger deste objeto e ativa
/// quando a regra (IMassRule) é cumprida: massa mínima (placas) ou sobrecarga (elevador, piso).
/// Extraído da PressurePlate para ser reutilizado por outros mecanismos.
///
/// Não tem campos no Inspector: quem o usa diz o que quer medir através de Configure().
/// Assim cada utilizador (ex.: PressurePlate) mantém a sua própria configuração.
/// Uma caixa agarrada pelo braço levita e não conta.
/// Pôr no mesmo GameObject do Collider que é trigger.
/// </summary>
[RequireComponent(typeof(Collider))]
public class MassSensor : MonoBehaviour, IActivationSource
{
    private LayerMask activators = ~0;
    private IMassRule rule = new MinimumMassRule(1f);
    private float lastReportedMass = -1f;

    // Rigidbody -> número de colliders desse corpo dentro do trigger
    private readonly Dictionary<Rigidbody, int> occupants = new Dictionary<Rigidbody, int>();
    private readonly List<Rigidbody> stale = new List<Rigidbody>();

    public bool IsActive { get; private set; }
    public float CurrentMass { get; private set; }
    public int OccupantCount => occupants.Count;
    public float RequiredMass => rule.Threshold; // massa mínima ou limite, consoante a regra

    public event Action<bool> ActivationChanged;   // true = ativou, false = desativou
    public event Action<float, float> MassChanged; // (massa atual, limiar da regra), só quando a soma muda

    // Atalho para o caso mais comum: ativa quando a massa chega a massRequired (placas)
    public void Configure(LayerMask activatorLayers, float massRequired) =>
        Configure(activatorLayers, new MinimumMassRule(massRequired));

    public void Configure(LayerMask activatorLayers, IMassRule massRule)
    {
        activators = activatorLayers;
        rule = massRule ?? throw new ArgumentNullException(nameof(massRule));
    }

    private void OnTriggerEnter(Collider other)
    {
        Rigidbody rb = other.attachedRigidbody;
        if (rb == null || (activators.value & (1 << other.gameObject.layer)) == 0) return;

        occupants[rb] = occupants.TryGetValue(rb, out int count) ? count + 1 : 1;
        Refresh();
    }

    private void OnTriggerExit(Collider other)
    {
        Rigidbody rb = other.attachedRigidbody;
        if (rb == null || !occupants.TryGetValue(rb, out int count)) return;

        if (count <= 1) occupants.Remove(rb);
        else occupants[rb] = count - 1;
        Refresh();
    }

    // Recalcula sempre: apanhar/largar uma caixa com o braço, esconder um objeto ou mudar a massa
    // de uma personagem (módulos) não geram eventos de trigger.
    private void FixedUpdate() => Refresh();

    public void Refresh()
    {
        CurrentMass = ComputeMass();

        if (!Mathf.Approximately(CurrentMass, lastReportedMass))
        {
            lastReportedMass = CurrentMass;
            MassChanged?.Invoke(CurrentMass, rule.Threshold);
        }

        bool active = rule.IsSatisfied(occupants.Count, CurrentMass);
        if (active == IsActive) return;

        IsActive = active;
        ActivationChanged?.Invoke(active);
    }

    private float ComputeMass()
    {
        stale.Clear();
        float total = 0f;

        foreach (KeyValuePair<Rigidbody, int> pair in occupants)
        {
            Rigidbody rb = pair.Key;

            if (rb == null || !rb.gameObject.activeInHierarchy)
            {
                stale.Add(rb);
                continue;
            }

            // Caixa agarrada pelo braço: está a levitar, não pesa
            if (rb.TryGetComponent(out MaterialObject box) && box.IsGrabbed) continue;

            total += rb.mass;
        }

        foreach (Rigidbody rb in stale) occupants.Remove(rb);
        return total;
    }
}