using System;
using UnityEngine;
using static Readme;

public enum GrappleTargetKind
{
    FixedPoint, // ponta de corrente, argola: massa infinita, nunca se move
    Body        // caixa ou personagem: pesa o que o Rigidbody pesa
}

/// <summary>
/// Marca um objeto como alvo do gancho. É opt-in: só o que tiver este componente se pode agarrar
/// (assim as correntes do teto só se apanham pela ponta: o collider da ponta leva o componente).
/// - FixedPoint: Mass infinita; o gancho puxa sempre a personagem até aqui.
/// - Body: usa a massa atual do Rigidbody (inclui os módulos que uma personagem leve).
/// </summary>
public class GrappleTarget : MonoBehaviour, IGrappleTarget
{
    [SerializeField] private GrappleTargetKind kind = GrappleTargetKind.Body;
    [SerializeField] private Transform attachPoint; // vazio = este objeto (ex.: a ponta da corrente)

    private Rigidbody body;
    private MaterialObject box; // se for uma caixa, não se agarra com o gancho enquanto o braço a segura
    private bool pulling;

    public Rigidbody Body => kind == GrappleTargetKind.Body ? body : null;

    public float Mass => kind == GrappleTargetKind.FixedPoint || body == null
        ? float.PositiveInfinity
        : body.mass;

    public Vector3 AttachPoint => attachPoint != null ? attachPoint.position : transform.position;

    public bool CanBeGrappled => box == null || !box.IsGrabbed;

    public event Action PullInterrupted;

    // Uma caixa puxada passa a contar como "agarrada": liberta as restrições de movimento, não pesa
    // nas placas, o braço não a apanha ao mesmo tempo e o reset da sala consegue largá-la.
    public void BeginPull()
    {
        if (pulling) return;
        pulling = true;

        if (box == null) return;
        box.SetGrabbed(true);
        box.ForcedRelease += OnForcedRelease;
    }

    public void EndPull()
    {
        if (!pulling) return;
        pulling = false;

        if (box == null) return;
        box.ForcedRelease -= OnForcedRelease;
        box.SetGrabbed(false);
    }

    private void OnForcedRelease() => PullInterrupted?.Invoke();

    private void OnDisable() => EndPull();

    private void Awake()
    {
        if (kind != GrappleTargetKind.Body) return;

        body = GetComponentInParent<Rigidbody>();
        box = GetComponentInParent<MaterialObject>();

        if (body == null)
            Debug.LogError($"{name}: um GrappleTarget do tipo Body precisa de um Rigidbody.", this);
    }
}