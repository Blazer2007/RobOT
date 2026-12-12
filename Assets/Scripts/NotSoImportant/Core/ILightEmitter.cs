using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Algo que ilumina (a lanterna, e no futuro outras luzes do cenário).
/// Os sensores de luz não conhecem a lanterna: só perguntam "este ponto está iluminado?".
/// </summary>
public interface ILightEmitter
{
    // target = colliders do objeto que pergunta (não contam como obstáculo à luz)
    bool Illuminates(Vector3 point, Collider[] target);
}

/// <summary>
/// Registo das luzes que estão ACESAS agora. Cada emissor regista-se ao acender e sai ao apagar;
/// os sensores percorrem esta lista. Assim nenhum dos lados precisa de procurar o outro na cena.
/// </summary>
public static class LightEmitters
{
    private static readonly List<ILightEmitter> active = new List<ILightEmitter>();

    public static IReadOnlyList<ILightEmitter> Active => active;

    public static void Register(ILightEmitter emitter)
    {
        if (emitter != null && !active.Contains(emitter)) active.Add(emitter);
    }

    public static void Unregister(ILightEmitter emitter) => active.Remove(emitter);

    public static bool IsLit(Vector3 point, Collider[] target)
    {
        for (int i = 0; i < active.Count; i++)
            if (active[i].Illuminates(point, target)) return true;
        return false;
    }

    // Ao entrar em Play sem "Domain Reload", a lista estática podia trazer lixo da sessão anterior
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ClearOnPlay() => active.Clear();
}
