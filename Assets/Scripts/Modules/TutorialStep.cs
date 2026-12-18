using System;
using UnityEngine;

/// <summary>
/// Um passo do tutorial de um módulo: o que dizer e que tecla (ou botão do rato) o conclui.
/// HoldSeconds = 0: conclui ao carregar. HoldSeconds maior que 0: conclui ao manter durante esse tempo.
/// Dados puros, guardados no ModuleData.
/// </summary>
/// <summary>Como se conclui um passo.</summary>
public enum TutorialCompletion
{
    Key,            // a tecla do passo
    Probe,          // um estado da habilidade ficar verdadeiro (ex.: "attached" no gancho)
    KeyWhileProbe   // a tecla só conta enquanto o estado for verdadeiro (ex.: C com o escudo levantado)
}

[Serializable]
public struct TutorialStep
{
    [TextArea(1, 3)] public string Text;      // ex.: "Mantém o clique esquerdo para agarrar a caixa"
    [Tooltip("Opcional: nome da condição que tem de se cumprir para este passo aparecer (ex.: \"luz\"). A cena liga o nome a uma zona ou sensor no ModuleTutorial. Vazio = aparece logo.")]
    public string ConditionId;
    [Tooltip("Key = a tecla; Probe = um estado da habilidade; KeyWhileProbe = a tecla só conta com o estado ativo.")]
    public TutorialCompletion Completion;
    [Tooltip("Estado da habilidade (ITutorialProbe). Gancho: target, attached, arrived. Escudo: held, panel, bubble, switched, platform.")]
    public string ProbeId;
    public KeyCode Key;                       // ex.: Mouse0, Space, C, G
    [Min(0f)] public float HoldSeconds;
}