using UnityEngine;

/// <summary>
/// Uma ação que se executa quando algo acontece (ligar/desligar coisas, fazer reaparecer
/// uma personagem...). Os ativadores (ActivationTrigger) combinam-se com ações sem
/// precisarem de uma subclasse por cada combinação.
/// instigator = quem provocou o evento (pode ser null se a fonte não o sabe).
/// </summary>
public interface IAction
{
    void Execute(GameObject instigator);
}
