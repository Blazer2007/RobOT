using UnityEngine;

/// <summary>
/// Move um Rigidbody em linha reta para um destino, por velocidade (respeita colisões).
/// Serve tanto para puxar a personagem como para trazer um alvo. Enquanto puxa, desliga a gravidade
/// e, se o corpo tiver um IMovementLock (PlayerMover), suspende o controlo normal. Ao chegar
/// fica parado no sítio (pendurado) até End().
/// </summary>
public sealed class RigidbodyPuller
{
    private Rigidbody body;
    private bool originalUseGravity;
    private IMovementLock movementLock;
    private IMomentumCarrier momentumCarrier;

    public bool IsActive => body != null;

    public void Begin(Rigidbody target)
    {
        End();

        body = target;
        originalUseGravity = body.useGravity;
        body.useGravity = false;

        movementLock = body.GetComponent<IMovementLock>();
        movementLock?.Lock(this);
        momentumCarrier = body.GetComponent<IMomentumCarrier>();
    }

    // Devolve true quando já está a stopDistance (ou menos) do destino.
    public bool Step(Vector3 destination, float speed, float stopDistance, float deltaTime)
    {
        if (body == null) return false;

        Vector3 toDestination = destination - body.position;
        float remaining = toDestination.magnitude - stopDistance;
        body.angularVelocity = Vector3.zero;

        if (remaining <= 0f)
        {
            body.linearVelocity = Vector3.zero;
            return true;
        }

        // Nunca anda mais do que falta num passo: não passa do destino
        float step = Mathf.Min(speed, remaining / deltaTime);
        body.linearVelocity = toDestination.normalized * step;
        return false;
    }

    // keepMomentum: a personagem mantém a velocidade com que vinha (durante maxCarryTime, a perder-se aos poucos).
    // Caixas (sem IMomentumCarrier): mantêm o embalo, limitado a maxReleaseSpeed, e caem a rodar livremente.
    public void End(bool keepMomentum = false, float maxCarryTime = 0f, float maxReleaseSpeed = 0f)
    {
        if (body == null) return;

        body.useGravity = originalUseGravity;
        Vector3 velocity = body.linearVelocity;
        movementLock?.Unlock(this);

        if (keepMomentum && momentumCarrier != null)
            momentumCarrier.CarryMomentum(new Vector3(velocity.x, 0f, velocity.z).magnitude, maxCarryTime);
        else if (keepMomentum && maxReleaseSpeed > 0f)
            body.linearVelocity = Vector3.ClampMagnitude(velocity, maxReleaseSpeed);
        else
            body.linearVelocity = Vector3.zero;

        body = null;
        movementLock = null;
        momentumCarrier = null;
    }
}