using UnityEngine;

/// <summary>
/// Piso que cede com peso a mais. Um MassSensor (num filho com trigger, logo acima da superfície)
/// mede a carga com a regra ExceedsMassRule; se a sobrecarga durar warningTime segundos, o piso desce
/// collapseOffset. Quando a carga volta ao normal, sobe de novo. A decisão "cede / volta" está no
/// CollapseTracker (lógica pura, testada em EditMode); aqui só se move o Rigidbody.
/// - IMovingSurface: quem está em cima é levado quando o piso desce ou sobe.
/// - IResetlable: o reset da sala repõe o piso (juntar um PuzzleResetTarget).
/// Não confundir com o Trapdoor, que aprisiona personagens e não mede peso.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class CollapsingFloor : MonoBehaviour, IMovingSurface, IResetlable
{
    [SerializeField] private MassSensor sensor;   // vazio = procura nos filhos
    [SerializeField] private LayerMask activators = ~0;
    [SerializeField][Min(0.1f)] private float maxMass = 2f;      // acima disto o piso cede
    [SerializeField][Min(0f)] private float warningTime = 0.75f; // segundos de sobrecarga antes de ceder
    [SerializeField] private Vector3 collapseOffset = new Vector3(0f, -3f, 0f); // posição cedida, relativa à normal (mundo)
    [SerializeField][Range(0.5f, 6f)] private float speed = 3f;

    private Rigidbody body;
    private CollapseTracker tracker;
    private Vector3 stablePosition;
    private Vector3 collapsedPosition;
    private bool overloaded;

    public Vector3 Velocity { get; private set; }
    public bool IsCollapsed => tracker != null && tracker.IsCollapsed;
    public float WarningProgress => tracker != null ? tracker.WarningProgress : 0f;
    public float MaxMass => maxMass;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        body.isKinematic = true;
        body.interpolation = RigidbodyInterpolation.Interpolate;

        if (sensor == null) sensor = GetComponentInChildren<MassSensor>();
        if (sensor != null) sensor.Configure(activators, new ExceedsMassRule(maxMass));
        else Debug.LogError($"{name}: falta um MassSensor (num filho com trigger).", this);

        tracker = new CollapseTracker(warningTime);

        // Guardamos as posições uma só vez: os destinos não "fogem" a cada passo
        stablePosition = transform.position;
        collapsedPosition = stablePosition + collapseOffset;
    }

    private void OnEnable()
    {
        if (sensor == null) return;

        sensor.ActivationChanged += OnOverloadChanged;
        overloaded = sensor.IsActive;
    }

    private void OnDisable()
    {
        if (sensor != null) sensor.ActivationChanged -= OnOverloadChanged;
    }

    private void OnOverloadChanged(bool isOverloaded) => overloaded = isOverloaded;

    private void FixedUpdate()
    {
        tracker.Tick(overloaded, Time.fixedDeltaTime);

        Vector3 target = tracker.IsCollapsed ? collapsedPosition : stablePosition;
        Vector3 current = body.position;
        Vector3 next = Vector3.MoveTowards(current, target, speed * Time.fixedDeltaTime);

        Velocity = (next - current) / Time.fixedDeltaTime;
        body.MovePosition(next);
    }

    public void ResetState()
    {
        tracker.Reset();
        Velocity = Vector3.zero;

        transform.position = stablePosition;
        body.position = stablePosition;
        Physics.SyncTransforms();

        if (sensor == null) return;
        sensor.Refresh();
        overloaded = sensor.IsActive;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Vector3 top = Application.isPlaying ? stablePosition : transform.position;
        Gizmos.DrawLine(top, top + collapseOffset);
        Gizmos.DrawWireSphere(top + collapseOffset, 0.2f);
    }
}
