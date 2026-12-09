using System;
using UnityEngine;

/// <summary>
/// Alvo de pontaria. Se uma personagem das layers escolhidas (o O.T) bater no centro com
/// velocidade suficiente, a fonte fica ativa e FICA ativa (não desliga sozinha) até ao reset.
/// É um IActivationSource, por isso liga-se como as placas e as alavancas:
/// - MovingPlatform (modo elevador) com este alvo como fonte -> a plataforma sobe e fica lá;
/// - ActivationRequirement no mesmo objeto -> a porta de saída usa-o como requisito.
/// O alvo não conhece a plataforma nem a porta. A decisão "acertou no centro?" está em BullseyeRule.
/// O eixo Z (azul) deste objeto tem de apontar para fora do alvo, para onde vem o O.T.
/// </summary>
public class BullseyeTarget : MonoBehaviour, IActivationSource, IInstigatorProvider, IResetlable
{
    [SerializeField] private LayerMask activators;       // layers que contam (ex.: OT)
    [SerializeField] private Transform center;           // vazio = o próprio objeto
    [SerializeField][Min(0.01f)] private float centerRadius = 0.15f;
    [SerializeField][Min(0.01f)] private float targetRadius = 1f;
    [SerializeField][Min(0f)] private float minImpactSpeed = 6f; // m/s contra o alvo

    public bool IsActive { get; private set; }
    public GameObject LastInstigator { get; private set; }

    public event Action<bool> ActivationChanged;

    private void OnCollisionEnter(Collision collision)
    {
        if (IsActive) return;
        if ((activators.value & (1 << collision.gameObject.layer)) == 0) return;

        ContactPoint contact = collision.GetContact(0);
        Transform origin = center != null ? center : transform;

        // Distância ao centro medida no plano do alvo (a profundidade não conta)
        Vector3 offset = Vector3.ProjectOnPlane(contact.point - origin.position, transform.forward);

        // Só conta a velocidade contra o alvo, para um raspão não valer
        float impactSpeed = Mathf.Abs(Vector3.Dot(collision.relativeVelocity, contact.normal));

        BullseyeZone zone = BullseyeRule.Evaluate(offset.magnitude, centerRadius, targetRadius,
                                                  impactSpeed, minImpactSpeed);
        if (zone != BullseyeZone.Center) return;

        IsActive = true;
        LastInstigator = collision.rigidbody != null ? collision.rigidbody.gameObject : collision.gameObject;
        ActivationChanged?.Invoke(true);
    }

    // Reset da sala (juntar um PuzzleResetTarget): o alvo volta a poder ser acertado
    public void ResetState()
    {
        bool wasActive = IsActive;

        IsActive = false;
        LastInstigator = null;

        if (wasActive) ActivationChanged?.Invoke(false);
    }

    private void OnDrawGizmosSelected()
    {
        Transform origin = center != null ? center : transform;

        Gizmos.matrix = Matrix4x4.TRS(origin.position, transform.rotation, Vector3.one);
        Gizmos.color = Color.yellow;
        DrawCircle(targetRadius);
        Gizmos.color = Color.red;
        DrawCircle(centerRadius);
    }

    // Círculo no plano XY local (o alvo "olha" para o eixo Z)
    private static void DrawCircle(float radius)
    {
        const int segments = 32;
        Vector3 previous = new Vector3(radius, 0f, 0f);

        for (int i = 1; i <= segments; i++)
        {
            float angle = i * Mathf.PI * 2f / segments;
            Vector3 next = new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f);
            Gizmos.DrawLine(previous, next);
            previous = next;
        }
    }
}