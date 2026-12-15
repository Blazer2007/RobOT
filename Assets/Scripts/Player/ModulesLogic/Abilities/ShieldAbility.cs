using UnityEngine;

/// <summary>
/// Habilidade "escudo". Dois modos no mesmo módulo:
/// - Segurado: mantém o clique esquerdo e um painel vertical fica à tua frente, na direção da mira.
///   Pára lasers direcionais (RayLaserBeam) e protege quem está atrás. Larga o clique e desaparece.
/// - Fixado: com o painel levantado, clica no botão direito para o deitar e deixar no ar como plataforma
///   (degrau). Dura platformLifetime segundos e só existe uma de cada vez por escudo.
/// Configuração em ModuleData: Range (distância do painel à personagem), Cooldown, EnergyPerSecond (segurar).
/// O custo de fixar está aqui (platformEnergyCost) porque é uma segunda ação do mesmo módulo.
/// Não altera o ModuleController nem nenhuma habilidade existente (OCP).
/// </summary>
public class ShieldAbility : MonoBehaviour, IRobotAbility
{
    [Header("Painel")]
    [SerializeField] private Vector3 heldSize = new Vector3(2f, 2f, 0.1f);
    [SerializeField] private Vector3 platformSize = new Vector3(2f, 0.2f, 2f);
    [SerializeField] private float chestHeight = 1f;              // altura de onde sai a mira
    [SerializeField] private Material panelMaterial;              // vazio = material por defeito

    [Header("Plataforma fixada")]
    [SerializeField] private KeyCode fixKey = KeyCode.Mouse1;
    [SerializeField][Min(0.5f)] private float platformLifetime = 10f;
    [SerializeField][Min(0f)] private float platformEnergyCost = 15f;

    private ModuleData data;
    private AbilityContext context;
    private Collider[] userColliders;
    private Rigidbody held;          // painel levantado (null = não está a segurar)
    private Rigidbody platform;      // última plataforma fixada
    private float nextUseTime;

    public void Setup(ModuleData moduleData) => data = moduleData;

    public bool CanUse(AbilityContext ctx) => data != null && held == null && Time.time >= nextUseTime;

    public void Use(AbilityContext ctx)
    {
        if (!CanUse(ctx)) return;

        context = ctx;
        userColliders = ctx.User.GetComponentsInChildren<Collider>();
        held = CreatePanel(heldSize);
        foreach (Collider c in userColliders) Physics.IgnoreCollision(held.GetComponent<Collider>(), c, true); // não te empurra a ti
        Place(held.position, held.rotation, true);
    }

    public void Release()
    {
        if (held == null) return;

        Destroy(held.gameObject);
        held = null;
        nextUseTime = Time.time + (data != null ? data.Cooldown : 0f);
    }

    private void OnDestroy() => Release(); // a plataforma já fixada fica (não é filha deste objeto)

    private void Update()
    {
        if (held != null && Time.timeScale > 0f && Input.GetKeyDown(fixKey)) FixAsPlatform();
    }

    private void FixedUpdate()
    {
        if (held == null) return;
        Place(Target(out Quaternion rotation), rotation, false);
    }

    private Vector3 Target(out Quaternion rotation)
    {
        Vector3 aim = context.AimRay.direction;
        Vector3 flat = Vector3.ProjectOnPlane(aim, Vector3.up);
        if (flat.sqrMagnitude < 0.0001f) flat = context.User.transform.forward;

        rotation = Quaternion.LookRotation(flat.normalized, Vector3.up); // painel vertical, de frente para a mira
        return context.User.transform.position + Vector3.up * chestHeight + aim * data.Range;
    }

    private void Place(Vector3 position, Quaternion rotation, bool instant)
    {
        if (instant)
        {
            position = Target(out rotation);
            held.position = position;
            held.rotation = rotation;
        }
        held.MovePosition(position);
        held.MoveRotation(rotation);
    }

    private void FixAsPlatform()
    {
        IEnergySupply energy = EnergyLocator.For(context.User);
        if (platformEnergyCost > 0f && energy != null && !energy.TrySpend(platformEnergyCost))
        {
            energy.NotifyDenied();
            return;
        }

        if (platform != null) Destroy(platform.gameObject); // só uma de cada vez

        platform = held;
        held = null;

        platform.transform.localScale = platformSize;
        platform.transform.rotation = Quaternion.Euler(0f, platform.rotation.eulerAngles.y, 0f); // deitado
        foreach (Collider c in userColliders)
            if (c != null) Physics.IgnoreCollision(platform.GetComponent<Collider>(), c, false); // já se pode pisar

        Destroy(platform.gameObject, platformLifetime);
        nextUseTime = Time.time + data.Cooldown;
    }

    private Rigidbody CreatePanel(Vector3 size)
    {
        GameObject panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
        panel.name = "ShieldPanel";
        panel.transform.localScale = size;
        if (panelMaterial != null) panel.GetComponent<Renderer>().sharedMaterial = panelMaterial;

        Rigidbody body = panel.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        return body;
    }
}
