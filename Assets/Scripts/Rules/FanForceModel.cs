using System;

/// <summary>
/// Regra da ventoinha em lógica pura (sem Unity), para poder ser testada em EditMode:
/// a força diminui linearmente com a distância e nunca é negativa.
/// </summary>
public static class FanForceModel
{
    public static float ForceAtDistance(float force, float forceOverDistance, float distance)
    {
        return Math.Max(0f, force - distance * forceOverDistance);
    }
}
