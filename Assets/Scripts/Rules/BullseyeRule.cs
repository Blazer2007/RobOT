/// <summary>
/// Regra do alvo em lógica pura , para poder ser testada em EditMode:
/// diz onde acertou, dependendo da distância ao centro e da velocidade do impacto.
/// Um impacto fraco nunca conta, mesmo que seja no centro.
/// </summary>
public enum BullseyeZone
{
    Miss,   // fora do alvo, ou impacto demasiado fraco
    Outer,  // dentro do alvo mas fora do centro
    Center  // este é o que ativa o puzzle
}

public static class BullseyeRule
{
    public static BullseyeZone Evaluate(float distanceFromCenter, float centerRadius, float targetRadius, float impactSpeed, float minImpactSpeed)                                 
    {
        if (impactSpeed < minImpactSpeed) return BullseyeZone.Miss;
        if (distanceFromCenter <= centerRadius) return BullseyeZone.Center;
        if (distanceFromCenter <= targetRadius) return BullseyeZone.Outer;
        return BullseyeZone.Miss;
    }
}
