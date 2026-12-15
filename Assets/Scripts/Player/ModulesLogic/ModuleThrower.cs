using UnityEngine;

/// <summary>
/// Lançar módulos. Segura G para carregar (mostra a trajetória) e larga para atirar o módulo principal
/// selecionado. Segura Shift + G para atirar o módulo extra. Botão direito cancela.
/// É independente do ModuleController: o Q continua exatamente igual (toque larga o principal,
/// segurar larga o extra). Pôr na mesma personagem e no mesmo enableWhileControlled que o ModuleController.
/// As contas estão em ThrowMath (testadas). Quem o recebe apanha-o com E, como qualquer módulo caído.
/// </summary>
[RequireComponent(typeof(ModuleController))]
public class ModuleThrower : MonoBehaviour
{
    [Header("Input")]
    [SerializeField] private KeyCode throwKey = KeyCode.G;
    [SerializeField] private KeyCode extraModifier = KeyCode.LeftShift;
    [SerializeField] private KeyCode cancelKey = KeyCode.Mouse1;

    [Header("Lançamento (alterar aqui o alcance)")]
    [SerializeField][Min(0.1f)] private float fullChargeSeconds = 1.2f;
    [SerializeField][Min(0f)] private float minSpeed = 4f;
    [SerializeField][Min(0f)] private float maxSpeed = 14f;
    [SerializeField][Range(0f, 45f)] private float arcDegrees = 15f;
    [SerializeField] private float chestHeight = 1f;
    [SerializeField] private float spawnDistance = 1f; // à frente da personagem, para não nascer dentro dela

    [Header("Pré-visualização")]
    [SerializeField][Min(2)] private int previewPoints = 40;
    [SerializeField] private float previewTimeStep = 0.05f;
    [SerializeField] private float lineWidth = 0.05f;
    [SerializeField] private Material lineMaterial;             // vazio = material simples por defeito
    [SerializeField] private LayerMask previewHitMask = ~0;     // onde a linha pára
    [SerializeField] private Camera aimCamera;                  // vazio = Camera.main

    private ModuleController controller;
    private LineRenderer line;
    private Vector3[] points;
    private bool charging;
    private bool forExtra;
    private float chargeStart;

    private void Awake()
    {
        controller = GetComponent<ModuleController>();
        if (aimCamera == null) aimCamera = Camera.main;

        points = new Vector3[previewPoints];
        line = new GameObject("ThrowPreview").AddComponent<LineRenderer>();
        line.transform.SetParent(transform, false);
        line.useWorldSpace = true;
        line.widthMultiplier = lineWidth;
        line.positionCount = 0;
        line.sharedMaterial = lineMaterial != null ? lineMaterial : new Material(Shader.Find("Sprites/Default"));
        line.enabled = false;
    }

    private void OnDisable() => Cancel(); // perdeu o controlo (Tab) a meio da carga

    private void Update()
    {
        if (Time.timeScale == 0f) { Cancel(); return; }

        if (!charging && Input.GetKeyDown(throwKey))
        {
            forExtra = Input.GetKey(extraModifier);
            if (CurrentModule() != null)
            {
                charging = true;
                chargeStart = Time.time;
                line.enabled = true;
            }
        }

        if (!charging) return;

        if (Input.GetKeyDown(cancelKey) || CurrentModule() == null) { Cancel(); return; }

        GetLaunch(out Vector3 origin, out Vector3 velocity);
        DrawPreview(origin, velocity);

        if (Input.GetKeyUp(throwKey)) Throw(origin, velocity);
    }

    private IModuleInfo CurrentModule() =>
        forExtra ? controller.Inventory.Extra : controller.Inventory.SelectedMain;

    private void GetLaunch(out Vector3 origin, out Vector3 velocity)
    {
        Vector3 aim = aimCamera != null
            ? aimCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f)).direction
            : transform.forward;
        Vector3 flat = Vector3.ProjectOnPlane(aim, Vector3.up);
        if (flat.sqrMagnitude < 1e-4f) flat = transform.forward;

        origin = transform.position + Vector3.up * chestHeight + flat.normalized * spawnDistance;

        float charge = ThrowMath.Charge01(Time.time - chargeStart, fullChargeSeconds);
        velocity = ThrowMath.Velocity(aim, arcDegrees, ThrowMath.Speed(charge, minSpeed, maxSpeed));
    }

    private void DrawPreview(Vector3 origin, Vector3 velocity)
    {
        ThrowMath.Trajectory(origin, velocity, Physics.gravity.y, previewTimeStep, points);

        int count = points.Length;
        for (int i = 1; i < points.Length; i++)
        {
            Vector3 segment = points[i] - points[i - 1];
            if (Physics.Raycast(points[i - 1], segment.normalized, out RaycastHit hit, segment.magnitude, previewHitMask, QueryTriggerInteraction.Ignore))
            {
                points[i] = hit.point;
                count = i + 1;
                break;
            }
        }

        line.positionCount = count;
        line.SetPositions(points); // só os primeiros "count" contam
    }

    private void Throw(Vector3 origin, Vector3 velocity)
    {
        IModuleInfo dropped = forExtra ? controller.Inventory.DropExtra() : controller.Inventory.DropSelectedMain();
        if (dropped is ModulePickup pickup) pickup.Throw(origin, Quaternion.identity, velocity);

        Cancel();
    }

    private void Cancel()
    {
        charging = false;
        if (line != null) line.enabled = false;
    }
}
