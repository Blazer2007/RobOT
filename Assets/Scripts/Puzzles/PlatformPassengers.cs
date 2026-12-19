using System;
using UnityEngine;

/// <summary>
/// Diz se as personagens exigidas (Rob, O.T, os dois ou qualquer uma) estão em cima da plataforma.
/// Só conta personagens (IControllable + tag Rob/OT): caixas e outros objetos são ignorados, tenham o peso que tiverem.
/// Vai no mesmo objeto da MovingPlatform e é ligado ao campo "Passengers" dela.
/// Usa uma consulta física por FixedUpdate numa caixa local, e não um trigger: assim não depende de onde o Unity
/// entrega os eventos de trigger numa plataforma com Rigidbody.
/// </summary>
public class PlatformPassengers : MonoBehaviour, IRequirement
{
    [SerializeField] private RequiredPassengers required = RequiredPassengers.Both;
    [SerializeField] private Vector3 boxCenter = new Vector3(0f, 1f, 0f); // relativo à plataforma, acima da superfície
    [SerializeField] private Vector3 boxSize = new Vector3(2f, 1.5f, 2f);
    [SerializeField] private LayerMask characterLayers; // Rob + OT (preenchido sozinho ao adicionar o componente)

    private readonly Collider[] hits = new Collider[16];
    private bool met;

    public bool IsMet => met;
    public event Action Changed;

    // Ao adicionar o componente, já vêm as layers das personagens
    private void Reset() => characterLayers = LayerMask.GetMask("Rob", "OT");

    private void OnEnable() => Refresh();

    private void OnDisable()
    {
        met = false;
        Changed?.Invoke();
    }

    private void FixedUpdate() => Refresh();

    private void Refresh()
    {
        bool robOn = false, otOn = false;

        int count = Physics.OverlapBoxNonAlloc(
            transform.TransformPoint(boxCenter),
            Vector3.Scale(boxSize, transform.lossyScale) * 0.5f,
            hits, transform.rotation, characterLayers, QueryTriggerInteraction.Ignore);

        for (int i = 0; i < count; i++)
        {
            if (!(hits[i].GetComponentInParent<IControllable>() is Component character)) continue;
            if (character.CompareTag("Rob")) robOn = true;
            else if (character.CompareTag("OT")) otOn = true;
        }

        bool now = PassengerRule.IsSatisfied(required, robOn, otOn);
        if (now == met) return;

        met = now;
        Changed?.Invoke();
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = met ? Color.green : Color.yellow;
        Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, transform.lossyScale);
        Gizmos.DrawWireCube(boxCenter, boxSize);
    }
}
