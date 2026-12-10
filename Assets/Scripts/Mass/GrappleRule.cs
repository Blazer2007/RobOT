/// <summary>Quem se move quando o gancho se prende a um alvo.</summary>
public enum GrappleOutcome
{
    PullUser,   // a personagem é puxada para o alvo
    PullTarget  // o alvo vem ter com a personagem
}

/// <summary>
/// Regra do gancho em lógica pura (sem Unity, testável em EditMode):
/// o mais pesado fica parado e o mais leve move-se. Alvo mais pesado do que tu -> és puxado;
/// alvo mais leve ou igual -> vem ter contigo. Um ponto fixo tem massa infinita: puxa-te sempre.
/// </summary>
public static class GrappleRule
{
    public static GrappleOutcome Resolve(float userMass, float targetMass)
    {
        return targetMass > userMass + MassRule.Tolerance
            ? GrappleOutcome.PullUser
            : GrappleOutcome.PullTarget;
    }
}
