/// <summary>Ativa quando a massa total chega à necessária (placas de pressão).</summary>
public sealed class MinimumMassRule : IMassRule
{
    public float Threshold { get; }

    public MinimumMassRule(float requiredMass) => Threshold = requiredMass;

    public bool IsSatisfied(int occupantCount, float totalMass) =>
        MassRule.IsSatisfied(occupantCount, totalMass, Threshold);
}
