using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Emissor do laser: só sabe da GEOMETRIA do feixe e de quais troços estão visíveis.
/// - Quem o desenha é o LaserBeamRenderer (escuta SegmentsChanged).
/// - Quem deteta quem o atravessa é o LaserSensor.
/// - É um IActivatable: pode ser ligado/desligado por requisitos ou ações.
/// A regra de cortar o feixe nos obstáculos está em LaserSegmenter (lógica pura, testada).
/// O feixe vai do centro para os dois lados ao longo do eixo X (transform.right).
/// </summary>
public class LaserBeam : MonoBehaviour, ILaserBeam, ILaserPreview
{
    [Header("Geometria")]
    [SerializeField] private float length = 10f;
    [SerializeField] private float detectionRadius = 0.05f;

    [Header("Corte visual do feixe")]
    [SerializeField] private LayerMask obstacleMask = ~0;
    [SerializeField] private float sampleSpacing = 0.05f;

    [SerializeField] private bool startOn = true;

    private readonly List<LaserSegment> segments = new List<LaserSegment>();
    private bool[] blocked = Array.Empty<bool>();

    public bool IsOn { get; private set; }
    public float Length => length;
    public float DetectionRadius => detectionRadius;
    public Vector3 Direction => transform.right;
    public Vector3 StartPoint => transform.position - Direction * length / 2f;
    public Vector3 EndPoint => StartPoint + Direction * length;

    // Os troços visíveis mudaram (lista vazia = feixe desligado). A lista é reutilizada: não a guardes.
    public event Action<ILaserBeam, IReadOnlyList<LaserSegment>> SegmentsChanged;

    private void Awake() => IsOn = startOn;

    public void SetLength(float value) => length = value;

    public void SetOn(bool on)
    {
        if (on == IsOn) return;

        IsOn = on;
        if (!on)
        {
            segments.Clear();
            SegmentsChanged?.Invoke(this, segments);
        }
    }

    // Física só no FixedUpdate: é quando o estado dos colliders muda
    private void FixedUpdate()
    {
        if (!IsOn) return;

        FindSegments(StartPoint, Direction, length, segments);
        SegmentsChanged?.Invoke(this, segments);
    }

    // O jogo e os gizmos usam a mesma conta, por isso mostram sempre o mesmo corte
    private void FindSegments(Vector3 start, Vector3 direction, float beamLength, List<LaserSegment> result)
    {
        float spacing = Mathf.Max(0.01f, sampleSpacing); // evita dividir por 0 se o Inspector tiver 0
        int samples = Mathf.CeilToInt(Mathf.Max(0f, beamLength) / spacing);
        if (blocked.Length != samples + 1) blocked = new bool[samples + 1];

        for (int i = 0; i <= samples; i++)
        {
            float distance = Mathf.Min(i * spacing, beamLength);
            blocked[i] = Physics.CheckSphere(start + direction * distance, detectionRadius, obstacleMask, QueryTriggerInteraction.Ignore);
        }

        LaserSegmenter.Build(blocked, beamLength, spacing, result);
    }

    // Para os gizmos (também os da LaserWall, que ainda não criou as linhas)
    public void GetPreview(Vector3 position, Quaternion rotation, float beamLength,
                           List<LaserSegment> result, out Vector3 start, out Vector3 direction)
    {
        direction = rotation * Vector3.right;
        start = position - direction * beamLength / 2f;
        FindSegments(start, direction, beamLength, result);
    }

    private void OnDrawGizmosSelected() =>
        LaserGizmos.Draw(this, transform.position, transform.rotation, length);
}