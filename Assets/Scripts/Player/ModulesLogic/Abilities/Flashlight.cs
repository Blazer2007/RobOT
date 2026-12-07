using UnityEngine;
/// <summary>
/// Habilidade "lanterna" (módulo principal, ativação por clique).
/// - Clique liga/desliga (não é preciso manter o clique).
/// - Fica ACESA quando trocas de personagem: dá para deixar o O.T parado (F) a iluminar algo.
/// - Vai na MÃO: procura na personagem um objeto vazio chamado "HandSocket" (o Rob tem um, na mão
///   direita; para acertar a posição, mexe-se nele no prefab do Rob). Sem ele, fica à frente da
///   personagem (handOffset). Quando o Rob tiver esqueleto, basta pôr o HandSocket no osso da mão.
/// - A lanterna NÃO é filha da personagem: só lhe segue a posição. A direção é ela que decide,
///   por isso não gira quando o O.T rola:
///     controlada      -> aponta para a mira (centro do ecrã)
///     não controlada  -> aponta para onde a personagem anda; parada, fica como estava
/// - Implementa ILightEmitter: os LightSensor do mapa perguntam-lhe se um ponto está iluminado.
/// Configuração em ModuleData: Range = alcance da luz (m), Cooldown = tempo mínimo entre cliques.
/// O cone (ângulo) e a intensidade ficam no componente Light do prefab.
/// </summary>
public class Flashlight : MonoBehaviour, IRobotAbility, ILightEmitter
{
    [SerializeField] private Light beam;                     // Spot Light (filho deste prefab)
    [SerializeField] private Transform model;                // modelo da lanterna (vazio = cilindro placeholder)
    [SerializeField] private Material placeholderMaterial;   // cor do cilindro placeholder
    [SerializeField] private string handSocketName = "HandSocket";
    [SerializeField] private Vector3 handOffset = new Vector3(0.3f, 0.5f, 0.3f); // sem HandSocket
    [SerializeField] private LayerMask obstacleLayers = ~0; // o que bloqueia a luz
    [SerializeField] private float maxAimDistance = 50f;
    [SerializeField] private float turnSpeed = 10f;          // rapidez a virar quando não é controlada
    [SerializeField] private AudioClip toggleSound;          // opcional ("clique" ao ligar/desligar)

    private readonly RaycastHit[] hits = new RaycastHit[16];
    private ModuleData data;
    private Transform user;
    private Transform handSocket;
    private Rigidbody userBody;
    private IControllable controllable;
    private Camera aimCamera;
    private Transform rig;        // pai da luz e do modelo, solto na cena (não roda com a personagem)
    private bool isOn;
    private float nextUseTime;

    public bool IsOn => isOn;

    public void Setup(ModuleData moduleData)
    {
        data = moduleData;
        if (beam != null)
        {
            beam.range = data.Range;
            beam.enabled = false;
        }
    }

    // O ModuleController instancia esta habilidade dentro da personagem: é assim que sabemos quem a usa
    private void Start()
    {
        var character = GetComponentInParent<ControllableCharacter>();
        user = character != null ? character.transform : transform.parent;
        if (user == null) return;

        userBody = user.GetComponent<Rigidbody>();
        controllable = user.GetComponent<IControllable>();
        handSocket = FindChild(user, handSocketName);
        aimCamera = Camera.main;
        BuildRig();
    }

    public bool CanUse(AbilityContext ctx) => data != null && beam != null && rig != null && Time.time >= nextUseTime;

    public void Use(AbilityContext ctx)
    {
        if (!CanUse(ctx)) return;
        if (ctx.Camera != null) aimCamera = ctx.Camera;

        nextUseTime = Time.time + data.Cooldown;
        SetOn(!isOn);

        if (toggleSound != null) AudioSource.PlayClipAtPoint(toggleSound, beam.transform.position);
    }

    // Não desliga ao largar o clique (nem ao trocar de personagem): é um interruptor
    public void Release() { }

    // Personagem desativada: a lanterna some com ela e sai do registo das luzes
    private void OnEnable()
    {
        if (rig != null) rig.gameObject.SetActive(true);
        if (isOn) LightEmitters.Register(this);
    }

    private void OnDisable()
    {
        LightEmitters.Unregister(this);
        if (rig != null) rig.gameObject.SetActive(false);
    }

    // Largar o módulo / trocar por outro destrói esta habilidade: leva a lanterna da mão
    private void OnDestroy()
    {
        if (rig != null) Destroy(rig.gameObject);
    }

    private void SetOn(bool on)
    {
        isOn = on;
        beam.enabled = on;
        if (on) LightEmitters.Register(this);
        else LightEmitters.Unregister(this);
    }

    // ---------- Posição e direção ----------

    private void BuildRig()
    {
        rig = new GameObject($"Flashlight ({user.name})").transform;
        rig.SetPositionAndRotation(HandPosition(), Quaternion.Euler(0f, user.eulerAngles.y, 0f));

        if (model == null) model = CreatePlaceholderModel();
        model.SetParent(rig, false);

        beam.transform.SetParent(rig, false);
        beam.transform.localPosition = new Vector3(0f, 0f, 0.2f); // a luz sai da ponta
        beam.transform.localRotation = Quaternion.identity;
    }

    private void LateUpdate()
    {
        if (rig == null || user == null) return;

        rig.position = HandPosition();

        bool controlled = controllable == null || controllable.IsControlled;
        if (controlled) AimAtCrosshair();
        else FaceMovement();
    }

    private Vector3 HandPosition()
    {
        if (handSocket != null) return handSocket.position;
        // Sem HandSocket: à frente da personagem, mas usando a direção da lanterna (não a do corpo, que pode rolar)
        Quaternion yaw = rig != null ? Quaternion.Euler(0f, rig.eulerAngles.y, 0f) : Quaternion.Euler(0f, user.eulerAngles.y, 0f);
        return user.position + yaw * handOffset;
    }

    private void AimAtCrosshair()
    {
        if (aimCamera == null) aimCamera = Camera.main;
        if (aimCamera == null) return;

        Ray aim = aimCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        Vector3 target = Physics.Raycast(aim, out RaycastHit hit, maxAimDistance, obstacleLayers, QueryTriggerInteraction.Ignore)
            && !hit.transform.IsChildOf(user)
            ? hit.point
            : aim.GetPoint(maxAimDistance);

        Vector3 dir = target - rig.position;
        if (dir.sqrMagnitude > 0.0001f) rig.rotation = Quaternion.LookRotation(dir);
    }

    private void FaceMovement()
    {
        if (userBody == null) return;
        Vector3 v = userBody.linearVelocity;
        v.y = 0f;
        if (v.sqrMagnitude < 0.04f) return; // parada (< 0.2 m/s): fica a apontar para onde estava

        Quaternion target = Quaternion.LookRotation(v.normalized);
        rig.rotation = Quaternion.Slerp(rig.rotation, target, turnSpeed * Time.deltaTime);
    }

    private Transform CreatePlaceholderModel()
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = "FlashlightModel (placeholder)";
        Destroy(go.GetComponent<Collider>()); // não pode empurrar nada nem tapar a luz
        go.transform.localScale = new Vector3(0.08f, 0.12f, 0.08f);
        go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); // deitado, a apontar para a frente
        go.transform.localPosition = new Vector3(0f, 0f, 0.08f);     // o cabo na mão, a ponta para fora
        if (placeholderMaterial != null) go.GetComponent<Renderer>().sharedMaterial = placeholderMaterial;
        return go.transform;
    }

    private static Transform FindChild(Transform root, string childName)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == childName) return t;
        return null;
    }

    // ---------- ILightEmitter ----------

    public bool Illuminates(Vector3 point, Collider[] target)
    {
        if (!isOn || beam == null) return false;

        Vector3 origin = beam.transform.position;
        Vector3 toPoint = point - origin;
        float distance = toPoint.magnitude;

        if (distance > beam.range || distance < 0.001f) return false;                             // longe demais
        if (Vector3.Angle(beam.transform.forward, toPoint) > beam.spotAngle * 0.5f) return false; // fora do cone

        return !IsBlocked(origin, toPoint / distance, distance, target);                           // há algo pelo meio?
    }

    private bool IsBlocked(Vector3 origin, Vector3 dir, float distance, Collider[] target)
    {
        int count = Physics.RaycastNonAlloc(origin, dir, hits, distance, obstacleLayers, QueryTriggerInteraction.Ignore);

        for (int i = 0; i < count; i++)
        {
            Collider c = hits[i].collider;
            if (user != null && c.transform.IsChildOf(user)) continue; // a própria personagem
            if (IsTarget(c, target)) continue;                         // o objeto iluminado
            return true;                                               // outra coisa tapa a luz
        }
        return false;
    }

    private static bool IsTarget(Collider c, Collider[] target)
    {
        if (target == null) return false;
        foreach (Collider t in target) if (t == c) return true;
        return false;
    }
}
