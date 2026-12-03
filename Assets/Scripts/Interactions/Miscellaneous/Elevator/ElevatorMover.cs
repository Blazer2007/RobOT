using System;
using UnityEngine;

/// <summary>
/// Movimento do elevador (vai no GameObject que tem o Rigidbody, o mesmo da cabine).
/// Só se preocupa em mover: não conhece botões, portas nem animações.
/// Vai e volta entre dois pisos: o de cima (posição inicial) e o de baixo (inicial + moveOffset).
/// - IMovingSurface: o Rob e o O.T são levados a bordo (como na MovingPlatform).
/// - IActivationSource: IsActive = "em viagem" (a esperar para partir ou a mover-se). Quem quiser
///   reagir (portas da cabine a fechar, por exemplo) usa um ActivationRequirement.
/// - Requisito opcional (IRequirement, ex.: ElevatorLoadLimit): sem ele cumprido, não parte; se deixar de
///   estar cumprido durante a espera, a partida é cancelada.
/// Estados: Idle (parado num piso) -> Waiting (espera) -> Moving -> Idle no outro piso.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class ElevatorMover : MonoBehaviour, IMovingSurface, IActivationSource, IResetlable
{
    private enum State { Idle, Waiting, Moving }

    [SerializeField] private Vector3 moveOffset = new Vector3(0f, -3f, 0f); // piso de baixo, relativo ao de cima (mundo)
    [SerializeField][Range(1f, 3f)] private float speed = 3f;
    [SerializeField] private float startDelay = 2f; // espera entre carregar no botão e arrancar
    [SerializeField] private MonoBehaviour travelRequirementBehaviour; // opcional: IRequirement que tem de estar cumprido para partir

    private Rigidbody body;
    private IRequirement travelRequirement;
    private Vector3 topPosition;
    private Vector3 bottomPosition;
    private Vector3 targetPosition;
    private float timer;
    private State state = State.Idle;
    private bool atTop = true;

    public Vector3 Velocity { get; private set; }
    public bool CanStart => state == State.Idle;
    public bool TravelAllowed => travelRequirement == null || travelRequirement.IsMet; // false = por exemplo, sobrecarregado
    public bool IsAtTop => atTop;                // só é fiável com o elevador parado
    public bool IsActive => state != State.Idle; // true = em viagem

    public event Action<bool> ActivationChanged; // true = partiu, false = parou
    public event Action ElevatorArrived;         // chegou a um piso (disparado depois do ActivationChanged(false))

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        body.isKinematic = true;
        body.interpolation = RigidbodyInterpolation.Interpolate;

        travelRequirement = travelRequirementBehaviour as IRequirement;
        if (travelRequirementBehaviour != null && travelRequirement == null)
            Debug.LogError($"{name}: {travelRequirementBehaviour.GetType().Name} não implementa IRequirement.", this);

        // Guardamos as posições uma só vez: os destinos não "fogem" a cada passo
        topPosition = transform.position;
        bottomPosition = topPosition + moveOffset;
        targetPosition = bottomPosition;
    }

    // Vai para o outro piso (de cima para baixo e vice-versa)
    public void Travel()
    {
        if (state != State.Idle || !TravelAllowed) return;

        targetPosition = atTop ? bottomPosition : topPosition;
        timer = startDelay;
        state = State.Waiting;
        ActivationChanged?.Invoke(true);
    }

    private void FixedUpdate()
    {
        switch (state)
        {
            case State.Waiting:
                Velocity = Vector3.zero;
                timer -= Time.fixedDeltaTime;
                if (timer <= 0f)
                {
                    if (TravelAllowed) state = State.Moving;
                    else CancelTravel(); // ficou sobrecarregado durante a espera
                }
                break;

            case State.Moving:
                MoveStep();
                break;

            default:
                Velocity = Vector3.zero;
                break;
        }
    }

    // Volta a Idle no mesmo piso. O ActivationChanged(false) faz as portas da cabine reabrir.
    private void CancelTravel()
    {
        state = State.Idle;
        Velocity = Vector3.zero;
        ActivationChanged?.Invoke(false);
    }

    private void MoveStep()
    {
        Vector3 current = body.position;
        Vector3 next = Vector3.MoveTowards(current, targetPosition, speed * Time.fixedDeltaTime);

        Velocity = (next - current) / Time.fixedDeltaTime;
        body.MovePosition(next);

        if ((next - targetPosition).sqrMagnitude < 0.000001f)
        {
            atTop = !atTop;
            state = State.Idle;
            Velocity = Vector3.zero;

            // Ordem importante: primeiro "parou", depois "chegou"
            ActivationChanged?.Invoke(false);
            ElevatorArrived?.Invoke();
        }
    }

    public void ResetState()
    {
        bool wasActive = IsActive;

        state = State.Idle;
        atTop = true;
        targetPosition = bottomPosition;
        timer = 0f;
        Velocity = Vector3.zero;

        transform.position = topPosition;
        body.position = topPosition;
        Physics.SyncTransforms();

        if (wasActive) ActivationChanged?.Invoke(false);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Vector3 top = Application.isPlaying ? topPosition : transform.position;
        Gizmos.DrawLine(top, top + moveOffset);
        Gizmos.DrawWireSphere(top + moveOffset, 0.2f);
    }
}