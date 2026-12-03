using UnityEngine;

/// <summary>
/// Interface opcional (ISP): uma fonte de ativação que sabe QUEM a ativou (ex.: o laser sabe
/// que personagem o atravessou). As ações que precisam do instigador usam-no; as fontes que
/// não o sabem (alavanca, placa...) não são obrigadas a implementar nada.
/// </summary>
public interface IInstigatorProvider
{
    GameObject LastInstigator { get; }
}
