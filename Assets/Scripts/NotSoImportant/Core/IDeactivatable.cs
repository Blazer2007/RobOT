/// <summary>
/// Uma fonte de ativação que se pode desligar de fora (ex.: a alavanca, quando o tempo da
/// alavanca temporizada acaba). Contrato à parte do IActivationSource (ISP): placas e checkpoints
/// não se desligam à força e não são obrigados a implementar nada.
/// </summary>
public interface IDeactivatable
{
    void Deactivate();
}
