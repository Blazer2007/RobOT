using UnityEngine;

/// <summary>
/// Contas puras do lançamento de módulos (sem cena): carga, velocidade, direção com arco e trajetória.
/// Testadas em ThrowMathTests. Quem lança (ModuleThrower) e quem desenha (a pré-visualização) usam as mesmas
/// funções, por isso a linha mostrada é a trajetória real.
/// </summary>
public static class ThrowMath
{
    // Carga de 0 a 1 conforme o tempo que se segurou a tecla
    public static float Charge01(float heldSeconds, float fullChargeSeconds) =>
        fullChargeSeconds <= 0f ? 1f : Mathf.Clamp01(heldSeconds / fullChargeSeconds);

    public static float Speed(float charge01, float minSpeed, float maxSpeed) =>
        Mathf.Lerp(minSpeed, maxSpeed, Mathf.Clamp01(charge01));

    // Velocidade inicial: direção da mira levantada arcDegrees (um arco), com o módulo dado
    public static Vector3 Velocity(Vector3 aim, float arcDegrees, float speed)
    {
        aim.Normalize();
        Vector3 right = Vector3.Cross(Vector3.up, aim);
        if (right.sqrMagnitude < 1e-6f) return aim * speed; // a apontar a direito para cima/baixo: sem arco

        return Quaternion.AngleAxis(-arcDegrees, right.normalized) * aim * speed;
    }

    // Preenche points com a posição a cada timeStep segundos (movimento com gravidade). Devolve quantos pontos.
    public static int Trajectory(Vector3 origin, Vector3 velocity, float gravityY, float timeStep, Vector3[] points)
    {
        for (int i = 0; i < points.Length; i++)
        {
            float t = i * timeStep;
            points[i] = origin + velocity * t + new Vector3(0f, 0.5f * gravityY * t * t, 0f);
        }
        return points.Length;
    }
}
