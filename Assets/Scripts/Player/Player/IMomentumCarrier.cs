/// <summary>
/// Quem sabe manter uma velocidade horizontal herdada (ex.: ao largar o gancho) em vez de a travar
/// logo, deixando-a perder-se aos poucos. Só o PlayerMover a implementa: caixas e outros objetos
/// continuam a cair parados ao serem largados.
/// </summary>
public interface IMomentumCarrier
{
    void CarryMomentum(float horizontalSpeed, float maxDuration);
}
