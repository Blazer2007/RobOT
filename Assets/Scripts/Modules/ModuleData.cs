using UnityEngine;

// Como o módulo é ativado
public enum ModuleActivation
{
    Click,   // Clique esquerdo (módulo principal selecionado)
    AirJump  // Salto no ar (propulsor)
}

// Só dados de configuração. O estado de execução (cooldown atual, objeto agarrado)
// fica nos componentes, porque este asset é partilhado por todas as instâncias.
[CreateAssetMenu(menuName = "RobOT/Module Data", fileName = "ModuleData")]
public class ModuleData : ScriptableObject, IModuleInfo
{
    [field: SerializeField] public string ModuleName { get; private set; } = "Módulo";
    [field: SerializeField] public Sprite Icon { get; private set; }
    [field: SerializeField] public ModuleSlotType SlotType { get; private set; } = ModuleSlotType.Main;
    [field: SerializeField] public ModuleActivation Activation { get; private set; } = ModuleActivation.Click;

    // Peso do próprio módulo: soma-se à massa da personagem que o leva (ver CharacterMass).
    // Não confundir com MaxMass, que é a massa máxima que a habilidade consegue levantar.
    [field: SerializeField, Min(0f)] public float Mass { get; private set; } = 1f;

    // Energia (ver EnergyPool). Valores a 0 = o módulo não gasta nada.
    // EnergyPerUse: gasta de uma vez ao ativar (ex.: cada salto do propulsor).
    // EnergyPerSecond: gasta enquanto a habilidade está ativa (ex.: braço ou gancho a segurar).
    [field: SerializeField, Min(0f)] public float EnergyPerUse { get; private set; } = 0f;
    [field: SerializeField, Min(0f)] public float EnergyPerSecond { get; private set; } = 0f;

    // Parâmetros das habilidades
    [field: SerializeField] public float Range { get; private set; } = 5f;
    [field: SerializeField] public float Force { get; private set; } = 10f;
    [field: SerializeField] public float Cooldown { get; private set; } = 0f;
    [field: SerializeField] public float MaxMass { get; private set; } = 10f; // massa máxima que consegue levantar (braço)

    // Prefab com o componente IRobotAbility; o ModuleController instancia-o ao equipar.
    // Pode ficar vazio (o módulo apanha-se e larga-se, mas não faz nada).
    [field: SerializeField] public GameObject AbilityPrefab { get; private set; }

    // Instruções mostradas quando o módulo é apanhado pela primeira vez (ver ModuleTutorial).
    // Vazio = sem tutorial.
    [field: SerializeField] public TutorialStep[] TutorialSteps { get; private set; } = System.Array.Empty<TutorialStep>();
}