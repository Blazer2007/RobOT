/// <summary>
/// Regra que decide, a partir da massa medida, se um MassSensor "dispara".
/// O sensor só conhece este contrato: placas, elevadores e pisos escolhem a regra que querem
/// (OCP: uma regra nova não obriga a mexer no sensor).
/// </summary>
public interface IMassRule
{
    float Threshold { get; }                                  // valor de referência (massa mínima ou limite)
    bool IsSatisfied(int occupantCount, float totalMass);     // true = o sensor ativa
}
