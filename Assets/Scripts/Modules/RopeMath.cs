using UnityEngine;

/// <summary>
/// Matemática da corda do gancho, pura (sem cenas nem Rigidbody) para poder ser testada em EditMode.
/// A corda tem um comprimento: com folga o corpo move-se à vontade; esticada, só deixa de se afastar
/// (é isso que faz a personagem balançar como um pêndulo).
/// </summary>
public static class RopeMath
{
    // Novo comprimento depois de recolher durante um passo: primeiro apanha a folga, nunca fica abaixo de minLength.
    public static float Reel(float length, float distance, float reelSpeed, float minLength, float deltaTime)
    {
        return Mathf.Max(minLength, Mathf.Min(length, distance) - reelSpeed * deltaTime);
    }

    // Velocidade de aproximação em linha reta ao ponto de ancoragem, sem embalo: no máximo a speed, a abrandar
    // à medida que chega (travagem constante de brakeDeceleration) e nunca passa de stopDistance. Zero se já chegou.
    public static Vector3 Approach(Vector3 position, Vector3 anchor, float speed, float stopDistance, float brakeDeceleration, float deltaTime)
    {
        Vector3 toAnchor = anchor - position;
        float remaining = toAnchor.magnitude - stopDistance;
        if (remaining <= 0f) return Vector3.zero;

        float brakingLimit = Mathf.Sqrt(2f * brakeDeceleration * remaining); // v² = 2·a·d
        return toAnchor.normalized * Mathf.Min(speed, brakingLimit, remaining / deltaTime);
    }

    // Velocidade de um corpo preso por uma corda. anchorVelocity = velocidade do ponto onde a corda está presa
    // (zero num ponto fixo). Com a corda esticada tira a parte da velocidade que se afasta da âncora e,
    // se já passou do comprimento, puxa de volta (no máximo a maxPullSpeed).
    public static Vector3 Constrain(Vector3 position, Vector3 velocity, Vector3 anchor, Vector3 anchorVelocity,
                                    float length, float deltaTime, float maxPullSpeed)
    {
        Vector3 offset = position - anchor;
        float distance = offset.magnitude;
        if (distance < 0.0001f || distance < length) return velocity; // corda com folga

        Vector3 outward = offset / distance;

        float awaySpeed = Vector3.Dot(velocity - anchorVelocity, outward);
        if (awaySpeed > 0f) velocity -= outward * awaySpeed;

        float excess = distance - length;
        if (excess > 0f) velocity -= outward * Mathf.Min(excess / deltaTime, maxPullSpeed);

        return velocity;
    }
}