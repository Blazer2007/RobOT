using UnityEngine;

/// <summary>Nome legível (em português) de uma tecla ou botão do rato, para os textos do tutorial.</summary>
public static class KeyLabels
{
    public static string Of(KeyCode key)
    {
        switch (key)
        {
            case KeyCode.Mouse0: return "clique esquerdo";
            case KeyCode.Mouse1: return "clique direito";
            case KeyCode.Mouse2: return "clique do meio";
            case KeyCode.Space: return "Espaço";
            case KeyCode.Return: return "Enter";
            case KeyCode.LeftShift:
            case KeyCode.RightShift: return "Shift";
            case KeyCode.LeftControl:
            case KeyCode.RightControl: return "Ctrl";
            case KeyCode.Tab: return "Tab";
            case KeyCode.Escape: return "Esc";
        }

        // "Alpha1" -> "1"
        string name = key.ToString();
        return name.StartsWith("Alpha") ? name.Substring(5) : name;
    }
}
