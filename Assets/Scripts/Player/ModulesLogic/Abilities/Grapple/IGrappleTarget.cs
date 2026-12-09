using UnityEngine;

/// <summary>
/// Algo a que o gancho se pode prender. O gancho só conhece este contrato (DIP): caixas,
/// personagens e pontas de corrente são todos tratados da mesma forma.
/// </summary>
public interface IGrappleTarget
{
    float Mass { get; }             // float.PositiveInfinity = ponto fixo (nunca se move)
    Vector3 AttachPoint { get; }    // onde o gancho se prende
    Rigidbody Body { get; }         // null = ponto fixo
    bool CanBeGrappled { get; }     // ex.: falso se estiver agarrado pelo braço
}
