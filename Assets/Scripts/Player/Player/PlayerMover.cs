// PlayerMover.cs
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(Collider))]
public class PlayerMover : MonoBehaviour, IResetlable, IGroundedState, IMovementLock, IMomentumCarrier
{
    [SerializeField] private MovementData data; // SO
    [SerializeField] private MonoBehaviour cameraViewSource;
    [SerializeField] private MonoBehaviour inputSource; // IMoveInput a usar; vazio = o primeiro IMoveInput deste GameObject
    [SerializeField] private LayerMask groundLayers = ~0;

    private Rigidbody body;
    private Collider bodyCollider;
    private Collider lastGroundCollider;
    private IMovingSurface currentSurface; // 
    private Vector3 inheritedVelocity;   // velocidade herdada da última superfície em que pisou
    private IMoveInput input;
    private ICameraView cameraView;
    private IControllable character; // opcional; sem ele a personagem conta sempre como controlada
    private readonly HashSet<object> movementLocks = new HashSet<object>(); // quem assumiu o movimento (ex.: o gancho)
    [SerializeField] private float carriedSpeedDecay = 4f; // m/s por segundo que a velocidade herdada do gancho perde
    private float carriedSpeed;      // limite de velocidade horizontal herdada (0 = sem velocidade herdada)
    private float carryTimeLeft;
    private bool carryLeftGround;

    public bool IsGrounded { get; private set; }

    // Quando não é o jogador a controlar, o input vem da IA (em coordenadas do mundo)
    // e a câmara não deve mexer nesta personagem
    private bool IsControlled => character == null || character.IsControlled;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        bodyCollider = GetComponent<Collider>();
        input = inputSource != null ? inputSource as IMoveInput : GetComponent<IMoveInput>();
        character = GetComponent<IControllable>();
        cameraView = cameraViewSource != null ? cameraViewSource.GetComponent<ICameraView>() : null;

        if (data == null || input == null || cameraView == null)
            enabled = false;
    }

    private void FixedUpdate()
    {
        CheckGround();

        // Outro sistema (gancho) controla o movimento: sem andar, saltar, gravidade extra nem rodar
        if (movementLocks.Count > 0)
        {
            input.ConsumeJump(); // descarta pedidos de salto para não saltar ao largar
            return;
        }

        UpdateCarry();
        Vector3 wishDir = GetWishDirection();
        ApplyHorizontalMovement(wishDir);
        TryJump();
        ApplyExtraGravity();
        Rotate(wishDir);
    }

    private void CheckGround()
    {
        Bounds b = bodyCollider.bounds;
        float radius = Mathf.Min(b.extents.x, b.extents.z) * 0.9f;
        float distance = b.extents.y - radius + data.GroundCheckDistance;

        bool hitGround = Physics.SphereCast(b.center, radius, Vector3.down, out RaycastHit hit,
            distance, groundLayers, QueryTriggerInteraction.Ignore);

        IsGrounded = hitGround && hit.normal.y >= Mathf.Cos(data.MaxSlopeAngle * Mathf.Deg2Rad);

        if (IsGrounded) UpdateSurface(hit.collider);
    }

    private void UpdateSurface(Collider ground)
    {
        if (ground != lastGroundCollider)
        {
            lastGroundCollider = ground;
            currentSurface = ground.GetComponentInParent<IMovingSurface>();
        }

        inheritedVelocity = currentSurface != null ? currentSurface.Velocity : Vector3.zero;
    }

    private Vector3 GetWishDirection()
    {
        Vector2 move = input.Move;
        Vector3 dir = Vector3.ClampMagnitude(new Vector3(move.x, 0f, move.y), 1f);
        return IsControlled ? cameraView.PlanarRotation * dir : dir;
    }

    private void ApplyHorizontalMovement(Vector3 wishDir)
    {
        Vector3 velocity = body.linearVelocity;
        Vector3 frame = new Vector3(inheritedVelocity.x, 0f, inheritedVelocity.z);

        // velocidade horizontal relativa à superfície onde está
        Vector3 horizontal = new Vector3(velocity.x, 0f, velocity.z) - frame;
        Vector3 target = wishDir * data.MoveSpeed;

        float rate = wishDir.sqrMagnitude > 0.0001f ? data.Acceleration : data.Deceleration;
        if (!IsGrounded) rate *= data.AirControl;

        //if (!IsControlled) return;
        if (carriedSpeed > 0f)
        {
            // Velocidade herdada do gancho: o jogador só a pode guiar (acelerar), nunca é travada de repente
            horizontal += wishDir * (data.Acceleration * (IsGrounded ? 1f : data.AirControl) * Time.fixedDeltaTime);
            horizontal = Vector3.ClampMagnitude(horizontal, carriedSpeed);
        }
        else
        {
            horizontal = Vector3.MoveTowards(horizontal, target, rate * Time.fixedDeltaTime);
        }

        // plataforma a descer: acompanha-a em vez de "flutuar"
        float y = velocity.y;
        if (IsGrounded && inheritedVelocity.y < 0f) y = Mathf.Min(y, inheritedVelocity.y);

        body.linearVelocity = new Vector3(horizontal.x + frame.x, y, horizontal.z + frame.z);
    }

    private void TryJump()
    {
        if (!IsGrounded || !input.ConsumeJump()) return;

        float jumpSpeed = Mathf.Sqrt(2f * -Physics.gravity.y * data.JumpHeight);
        Vector3 velocity = body.linearVelocity;
        velocity.y = jumpSpeed;
        body.linearVelocity = velocity;
        IsGrounded = false;
    }

    private void ApplyExtraGravity()
    {
        if (body.linearVelocity.y < 0f)
            body.AddForce(Physics.gravity * (data.FallGravityMultiplier - 1f), ForceMode.Acceleration);
    }

    private void Rotate(Vector3 wishDir)
    {
        Quaternion target;
        if (IsControlled && cameraView.AlignsCharacterToView) target = cameraView.PlanarRotation;
        else if (wishDir.sqrMagnitude > 0.0001f) target = Quaternion.LookRotation(wishDir);
        else return;

        body.MoveRotation(Quaternion.RotateTowards(body.rotation, target, data.TurnSpeed * Time.fixedDeltaTime));
    }
    // Chamado ao largar o gancho: a velocidade horizontal que trazias perde-se aos poucos
    public void CarryMomentum(float horizontalSpeed, float maxDuration)
    {
        if (data == null || horizontalSpeed <= data.MoveSpeed) return; // nada de extra para manter

        carriedSpeed = horizontalSpeed;
        carryTimeLeft = maxDuration;
        carryLeftGround = false;
    }

    private void UpdateCarry()
    {
        if (carriedSpeed <= 0f) return;

        carryTimeLeft -= Time.fixedDeltaTime;
        if (!IsGrounded) carryLeftGround = true;
        carriedSpeed = Mathf.MoveTowards(carriedSpeed, 0f, carriedSpeedDecay * Time.fixedDeltaTime);

        bool landed = IsGrounded && carryLeftGround;
        if (landed || carryTimeLeft <= 0f || carriedSpeed <= data.MoveSpeed) carriedSpeed = 0f;
    }

    public void Lock(object owner) => movementLocks.Add(owner);
    public void Unlock(object owner) => movementLocks.Remove(owner);

    public void ResetState()
    {
        movementLocks.Clear();
        carriedSpeed = 0f;
        if (body != null) body.useGravity = true; // o gancho desliga a gravidade enquanto puxa
        inheritedVelocity = Vector3.zero;
        lastGroundCollider = null;
        currentSurface = null;
        IsGrounded = false;
    }
}