/// <summary>Ativa quando a massa total passa do limite: sobrecarga (elevador, piso que cede).</summary>
public sealed class ExceedsMassRule : IMassRule
{
    public float Threshold { get; }

    public ExceedsMassRule(float maxMass) => Threshold = maxMass;

    public bool IsSatisfied(int occupantCount, float totalMass) =>
        MassRule.IsExceeded(occupantCount, totalMass, Threshold);
}
