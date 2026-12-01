// O inventário só precisa de saber o nome, o tipo de slot e o peso do módulo.
// Assim depende desta abstração (DIP) e não do ScriptableObject concreto,
// o que permite testá-lo sem assets nem cena.

public enum ModuleSlotType
{
    Main, // Slots principais (2): braço magnético, lanterna, escudo...
    Extra // Slot extra (1): propulsor e futuros objetos extra
}

public interface IModuleInfo
{
    string ModuleName { get; }
    ModuleSlotType SlotType { get; }
    float Mass { get; } // peso do módulo enquanto está no inventário de uma personagem
}