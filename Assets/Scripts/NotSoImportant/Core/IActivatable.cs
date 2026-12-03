/// <summary>
/// Algo que se pode ligar e desligar (ventoinha, laser, luz...).
/// É o "lado que recebe" do IActivationSource: quem decide ligar/desligar (requisitos,
/// ações, cheats) só conhece este contrato, não a ventoinha nem o laser em concreto.
/// </summary>
public interface IActivatable
{
    bool IsOn { get; }
    void SetOn(bool on);
}
