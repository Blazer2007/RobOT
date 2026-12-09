/// <summary>
/// Permite a outro sistema (ex.: o gancho) assumir o movimento de uma personagem.
/// Enquanto houver pelo menos um bloqueio, o controlo normal (andar, saltar, rodar) fica suspenso.
/// Cada bloqueio tem um dono, para vários sistemas não se atropelarem ao desbloquear.
/// </summary>
public interface IMovementLock
{
    void Lock(object owner);
    void Unlock(object owner);
}
