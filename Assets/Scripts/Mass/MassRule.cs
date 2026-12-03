/// <summary>
/// Regra de ativação por massa, em lógica pura (sem Unity), para poder ser testada em EditMode.
/// É a mesma regra que a PressurePlate usava antes de ser extraída para o MassSensor.
/// </summary>
public static class MassRule
{
    // Margem para evitar falhas por erros de vírgula flutuante (ex.: 0.1f + 0.2f vs 0.3f).
    public const float Tolerance = 0.0001f;

    /// <summary>Ativa quando há pelo menos um ocupante e a massa total chega à necessária.</summary>
    public static bool IsSatisfied(int occupantCount, float totalMass, float requiredMass)
    {
        return occupantCount > 0 && totalMass >= requiredMass - Tolerance;
    }

    /// <summary>Sobrecarga: há ocupantes e a massa total passa do limite (igual ao limite ainda é aceite).</summary>
    public static bool IsExceeded(int occupantCount, float totalMass, float maxMass)
    {
        return occupantCount > 0 && totalMass > maxMass + Tolerance;
    }
}