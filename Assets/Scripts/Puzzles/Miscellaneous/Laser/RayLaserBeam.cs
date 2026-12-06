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
public class RayLaserBeam : MonoBehaviour, ILaserBeam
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
        int count = Physics.RaycastNonAlloc(StartPoint, Direction, hits, maxLength, obstacleMask, QueryTriggerInteraction.Ignore);

        float nearest = maxLength;
        Collider nearestCollider = null;

        for (int i = 0; i < count; i++)
        {
            if (hits[i].collider.transform.IsChildOf(transform)) continue; // o próprio emissor

            if (hits[i].distance < nearest)
            {
                nearest = hits[i].distance;
                nearestCollider = hits[i].collider;
            }
        }

        CurrentLength = nearest;
        HitCollider = nearestCollider;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawLine(transform.position, transform.position + transform.forward * maxLength);
    }
}