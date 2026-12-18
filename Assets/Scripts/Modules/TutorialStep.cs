using System;
using UnityEngine;

/// <summary>
/// Um passo do tutorial de um módulo: o que dizer e que tecla (ou botão do rato) o conclui.
/// HoldSeconds = 0: conclui ao carregar. HoldSeconds maior que 0: conclui ao manter durante esse tempo.
/// Dados puros, guardados no ModuleData.
/// </summary>
[Serializable]
public struct TutorialStep
{
    [TextArea(1, 3)] public string Text;      // ex.: "Mantém o clique esquerdo para agarrar a caixa"
    [Tooltip("Opcional: nome da condição que tem de se cumprir para este passo aparecer (ex.: \"luz\"). A cena liga o nome a uma zona ou sensor no ModuleTutorial. Vazio = aparece logo.")]
    public string ConditionId;
    public KeyCode Key;                       // ex.: Mouse0, Space, C, G
    [Min(0f)] public float HoldSeconds;
}