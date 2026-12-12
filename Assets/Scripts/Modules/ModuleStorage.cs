using System;
using System.Collections.Generic;

/// <summary>
/// Armazém de módulos partilhado pelas estações de um nível. Classe C# pura (sem Unity):
/// só decide o que entra e sai e avisa; quem mostra e move objetos são a estação e o painel.
/// Cada módulo é um objeto único, por isso não pode estar guardado duas vezes.
/// Capacidade por defeito: sem limite (um lugar por módulo).
/// </summary>
public class ModuleStorage
{
    private readonly List<IModuleInfo> modules = new List<IModuleInfo>();

    public int Capacity { get; }
    public int Count => modules.Count;
    public bool IsFull => modules.Count >= Capacity;
    public IReadOnlyList<IModuleInfo> Modules => modules;

    public event Action<IModuleInfo> ModuleStored;
    public event Action<IModuleInfo> ModuleWithdrawn;

    public ModuleStorage(int capacity = int.MaxValue)
    {
        Capacity = Math.Max(1, capacity);
    }

    public bool Contains(IModuleInfo module) => module != null && modules.Contains(module);

    public bool TryStore(IModuleInfo module)
    {
        if (module == null || IsFull || modules.Contains(module)) return false;

        modules.Add(module);
        ModuleStored?.Invoke(module);
        return true;
    }

    public bool TryWithdraw(IModuleInfo module)
    {
        if (module == null || !modules.Remove(module)) return false;

        ModuleWithdrawn?.Invoke(module);
        return true;
    }
}
