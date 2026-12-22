using UnityEngine;

/// <summary>
/// Guarda o estado de um Rigidbody que o gancho está a controlar (serve para a personagem e para uma caixa):
/// gravidade, bloqueio do controlo normal (se tiver um IMovementLock, como o PlayerMover) e o que fazer ao largar.
/// Começa com a gravidade desligada e o controlo bloqueado; o gancho liga/desliga cada coisa conforme precisa.
/// Quem move o corpo (a corda) é o gancho.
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

    public Rigidbody Body => body;

    public void SetGravity(bool on)
    {
        if (body != null) body.useGravity = on;
    }

    // Bloquear/desbloquear o controlo normal (andar, saltar). Pode repetir-se sem problema.
    public void SetControlLocked(bool locked)
    {
        if (locked) movementLock?.Lock(this);
        else movementLock?.Unlock(this);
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