using UnityEngine;

/// <summary>
/// Habilidade "escudo". Mantém o clique esquerdo para o levantar. Dois formatos, trocados com modeKey (C)
/// enquanto o seguras (o formato escolhido fica para a próxima vez):
/// - Projeção: painel vertical à tua frente, na direção da mira. Pára lasers direcionais (RayLaserBeam).
///   Com o painel levantado, o botão direito deita-o e deixa-o no ar como plataforma (platformLifetime s).
/// - Proteção em área: esfera à volta de quem usa, que o segue. Protege todos os lados. Não se fixa.
/// Configuração em ModuleData: Range (distância do painel), Cooldown, EnergyPerSecond (segurar).
/// O custo de fixar está aqui (platformEnergyCost) porque é uma segunda ação do mesmo módulo.
/// Não altera o ModuleController nem nenhuma habilidade existente (OCP).
/// </summary>
public class ShieldAbility : MonoBehaviour, IRobotAbility, ITutorialProbe, ILaserProtection
{
    [Header("Projeção (painel)")]
    [SerializeField] private Vector3 heldSize = new Vector3(2f, 2f, 0.1f);
    [SerializeField] private Vector3 platformSize = new Vector3(2f, 0.2f, 2f);

    [Header("Proteção em área (esfera)")]
    [SerializeField][Min(0.5f)] private float bubbleRadius = 1.2f;   // maior que o collider de quem a usa

    [Header("Geral")]
    [SerializeField] private float chestHeight = 1f;                 // altura do centro (mira e esfera). Põe a altura do centro do robô
    [SerializeField] private Material panelMaterial;                 // vazio = material por defeito. Para a esfera, usa um transparente
    [SerializeField] private KeyCode modeKey = KeyCode.C;            // troca projeção <-> proteção em área

    [Header("Plataforma fixada")]
    [SerializeField] private KeyCode fixKey = KeyCode.Mouse1;
    [SerializeField][Min(0.5f)] private float platformLifetime = 10f;
    [SerializeField][Min(0f)] private float platformEnergyCost = 15f;

    private ModuleData data;
    private AbilityContext context;
    private Collider[] userColliders;
    private Rigidbody held;          // painel/esfera levantado (null = não está a segurar)
    private Rigidbody platform;      // última plataforma fixada
    private bool bubble;             // formato atual: false = projeção, true = proteção em área
    private float nextUseTime;
    private int switchedFrame = -10; // frame em que se trocou de formato (para o tutorial)

    public bool IsBubble => bubble;
    public bool isProtected => held != null && bubble;

    // Para o tutorial (ITutorialProbe): held, panel, bubble, switched (acabou de trocar), platform
    public bool? Probe(string id, AbilityContext ctx)
    {
        switch (id)
        {
            case "held": return held != null;
            case "panel": return held != null && !bubble;
            case "bubble": return held != null && bubble;
            case "switched": return Time.frameCount - switchedFrame <= 1;
            case "platform": return platform != null;
            default: return null;
        }
    }

    public string KeyLabel(string token)
    {
        switch (token)
        {
            case "use": return KeyLabels.Of(KeyCode.Mouse0);
            case "mode": return KeyLabels.Of(modeKey);
            case "fix": return KeyLabels.Of(fixKey);
            default: return null;
        }
    }

    public void Setup(ModuleData moduleData) => data = moduleData;

    public bool CanUse(AbilityContext ctx) => data != null && held == null && Time.time >= nextUseTime;

    public void Use(AbilityContext ctx)
    {
        if (!CanUse(ctx)) return;

        context = ctx;
        userColliders = ctx.User.GetComponentsInChildren<Collider>();
        SpawnHeld();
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
        if (held == null || Time.timeScale <= 0f) return;

        if (Input.GetKeyDown(modeKey))
        {
            bubble = !bubble;
            switchedFrame = Time.frameCount;
            Destroy(held.gameObject);
            SpawnHeld();
        }
        else if (!bubble && Input.GetKeyDown(fixKey))
        {
            FixAsPlatform();
        }
    }

    private void FixedUpdate()
    {
        if (held == null) return;
        held.MovePosition(Target(out Quaternion rotation));
        held.MoveRotation(rotation);
    }

    private void SpawnHeld()
    {
        held = CreatePanel();
        foreach (Collider c in userColliders) Physics.IgnoreCollision(held.GetComponent<Collider>(), c, true); // não te empurra a ti

        held.position = Target(out Quaternion rotation);
        held.rotation = rotation;
    }

    private Vector3 Target(out Quaternion rotation)
    {
        Vector3 center = context.User.transform.position + Vector3.up * chestHeight;

        if (bubble)
        {
            rotation = Quaternion.identity;
            return center;
        }

        Vector3 aim = context.AimRay.direction;
        Vector3 flat = Vector3.ProjectOnPlane(aim, Vector3.up);
        if (flat.sqrMagnitude < 0.0001f) flat = context.User.transform.forward;

        rotation = Quaternion.LookRotation(flat.normalized, Vector3.up); // painel vertical, de frente para a mira
        return center + aim * data.Range;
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

    private Rigidbody CreatePanel()
    {
        GameObject panel = GameObject.CreatePrimitive(bubble ? PrimitiveType.Sphere : PrimitiveType.Cube);
        panel.name = bubble ? "ShieldBubble" : "ShieldPanel";
        panel.transform.localScale = bubble ? Vector3.one * bubbleRadius * 2f : heldSize;
        if (panelMaterial != null) panel.GetComponent<Renderer>().sharedMaterial = panelMaterial;

        Rigidbody body = panel.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        return body;
    }
}