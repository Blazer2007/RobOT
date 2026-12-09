using UnityEngine;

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

    public Rigidbody Body => kind == GrappleTargetKind.Body ? body : null;

    public float Mass => kind == GrappleTargetKind.FixedPoint || body == null
        ? float.PositiveInfinity
        : body.mass;

    public Vector3 AttachPoint => attachPoint != null ? attachPoint.position : transform.position;

    public bool CanBeGrappled => box == null || !box.IsGrabbed;

    private void Awake()
    {
        if (kind != GrappleTargetKind.Body) return;

        body = GetComponentInParent<Rigidbody>();
        box = GetComponentInParent<MaterialObject>();

        if (body == null)
            Debug.LogError($"{name}: um GrappleTarget do tipo Body precisa de um Rigidbody.", this);
    }
}
