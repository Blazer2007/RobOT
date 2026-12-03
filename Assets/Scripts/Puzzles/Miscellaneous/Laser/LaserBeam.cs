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
public class LaserBeam : MonoBehaviour, IActivatable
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
    public event Action<LaserBeam, IReadOnlyList<LaserSegment>> SegmentsChanged;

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

        SampleBlockedPoints();
        LaserSegmenter.Build(blocked, length, sampleSpacing, segments);
        SegmentsChanged?.Invoke(this, segments);
    }

    private void SampleBlockedPoints()
    {
        int samples = Mathf.CeilToInt(length / sampleSpacing);
        if (blocked.Length != samples + 1) blocked = new bool[samples + 1];

        Vector3 start = StartPoint;
        Vector3 direction = Direction;

        for (int i = 0; i <= samples; i++)
        {
            float distance = Mathf.Min(i * sampleSpacing, length);
            blocked[i] = Physics.CheckSphere(start + direction * distance, detectionRadius, obstacleMask, QueryTriggerInteraction.Ignore);
        }
    }
}