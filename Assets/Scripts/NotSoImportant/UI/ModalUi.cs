using UnityEngine;

/// <summary>
/// Diz se há um painel modal aberto (ex.: a estação de módulos). O menu de pausa consulta isto para
/// não abrir com Esc por cima do painel e para deixar o cursor livre.
/// </summary>
public static class ModalUi
{
    private static int openCount;

    public static bool IsOpen => openCount > 0;

    public static void Open() => openCount++;
    public static void Close() => openCount = Mathf.Max(0, openCount - 1);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnLoad() => openCount = 0;
}
