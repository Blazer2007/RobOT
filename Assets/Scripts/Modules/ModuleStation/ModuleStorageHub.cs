using UnityEngine;

/// <summary>
/// Dono do armazém de módulos do nível. Pôr UM na cena: todas as estações usam o mesmo armazém,
/// por isso o que se guarda numa estação levanta-se noutra. Não é IResetlable de propósito:
/// reiniciar uma sala não devolve ao chão o que está guardado (como o inventário).
/// Os módulos guardados são os próprios ModulePickup, escondidos (IsHeld), por isso o reset
/// das salas também os deixa em paz.
/// </summary>
public class ModuleStorageHub : MonoBehaviour
{
    public ModuleStorage Storage { get; } = new ModuleStorage();
}
