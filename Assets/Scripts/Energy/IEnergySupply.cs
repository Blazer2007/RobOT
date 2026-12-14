/// <summary>
/// Reserva de energia que se pode gastar e recarregar. Módulos, estação e baterias dependem
/// deste contrato e não de quem guarda a energia (uma partilhada ou uma por personagem).
/// </summary>
public interface IEnergySupply : IEnergyReadout
{
    bool CanAfford(float amount);
    bool TrySpend(float amount);        // tudo ou nada: custos por uso
    float Drain(float amount);          // gasta até onde houver: custos por segundo. Devolve o que gastou
    float Add(float amount);            // recarrega sem passar do máximo. Devolve o que entrou
    float Remove(float amount);         // tira sem passar de zero (ex.: devolver a energia de uma bateria)
    void EnsureMinimum(float minimum);  // sobe até ao mínimo; nunca baixa
    void NotifyDenied();                // quem foi recusado avisa a UI
}
