using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Laser direcional: nasce no emissor e segue numa só direção (transform.forward, o eixo azul),
/// parando no primeiro obstáculo. Ao contrário do LaserBeam, não continua depois dos objetos.
/// - Os colliders do próprio emissor (este objeto e filhos) são ignorados.
/// - Com um LaserSensor ao lado, ativa quando o PRIMEIRO objeto atingido está nas suas layers
///   (uma caixa à frente protege a personagem que está atrás).
/// - HitCollider diz o que o feixe está a tocar (útil para um futuro recetor).
/// Serve com o mesmo LaserBeamRenderer e LaserSensor do outro laser.
/// </summary>
public class RayLaserBeam : MonoBehaviour, ILaserBeam, ILaserPreview
{
    private const int MaxHits = 16;

    [SerializeField] private float maxLength = 20f;
    [SerializeField] private float detectionRadius = 0.05f;
    [SerializeField] private LayerMask obstacleMask = ~0; // o que pára o feixe
    [SerializeField] private bool startOn = true;

    private readonly RaycastHit[] hits = new RaycastHit[MaxHits];
    private readonly List<LaserSegment> segments = new List<LaserSegment>();

    public bool IsOn { get; private set; }
    public float CurrentLength { get; private set; }
    public Collider HitCollider { get; private set; } // null se o feixe vai até ao fim sem tocar em nada
    public float DetectionRadius => detectionRadius;
    public Vector3 Direction => transform.forward;
    public Vector3 StartPoint => transform.position;
    public Vector3 EndPoint => StartPoint + Direction * CurrentLength;

    public event Action<ILaserBeam, IReadOnlyList<LaserSegment>> SegmentsChanged;

    private void Awake()
    {
        IsOn = startOn;
        CurrentLength = maxLength;
    }

    public void SetLength(float value) => maxLength = value;

    public void SetOn(bool on)
    {
        if (on == IsOn) return;

        IsOn = on;
        if (!on)
        {
            HitCollider = null;
            segments.Clear();
            SegmentsChanged?.Invoke(this, segments);
        }
    }

    // Física só no FixedUpdate: é quando o estado dos colliders muda
    private void FixedUpdate()
    {
        if (!IsOn) return;

        FindFirstObstacle();

        segments.Clear();
        segments.Add(new LaserSegment(0f, CurrentLength));
        SegmentsChanged?.Invoke(this, segments);
    }

    private void FindFirstObstacle()
    {
        CurrentLength = FindLength(StartPoint, Direction, maxLength, out Collider hit);
        HitCollider = hit;
    }

    // O jogo e os gizmos usam a mesma conta, por isso mostram sempre o mesmo corte
    private float FindLength(Vector3 start, Vector3 direction, float beamLength, out Collider nearestCollider)
    {
        int count = Physics.RaycastNonAlloc(start, direction, hits, beamLength, obstacleMask, QueryTriggerInteraction.Ignore);
        float nearest = beamLength;
        nearestCollider = null;

        for (int i = 0; i < count; i++)
        {
            if (hits[i].collider.transform.IsChildOf(transform)) continue; // o próprio emissor
            if (hits[i].distance >= nearest) continue;

            nearest = hits[i].distance;
            nearestCollider = hits[i].collider;
        }

        return nearest;
    }

    // Para os gizmos (também os da LaserWall, que ainda não criou as linhas)
    public void GetPreview(Vector3 position, Quaternion rotation, float beamLength,
                           List<LaserSegment> result, out Vector3 start, out Vector3 direction)
    {
        start = position;
        direction = rotation * Vector3.forward;
        result.Clear();

        float visible = FindLength(start, direction, beamLength, out _);
        if (visible > 0.001f) result.Add(new LaserSegment(0f, visible));
    }

    private void OnDrawGizmosSelected() =>
        LaserGizmos.Draw(this, transform.position, transform.rotation, maxLength);
}