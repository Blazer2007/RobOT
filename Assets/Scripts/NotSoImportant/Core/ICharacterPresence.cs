using UnityEngine;

/// <summary>
/// Uma zona que sabe QUAL personagem está lá dentro (e não só se há alguém).
/// O tutorial usa-o para só mostrar o passo a quem apanhou o módulo.
/// </summary>
public interface ICharacterPresence
{
    bool Contains(GameObject character);
}
