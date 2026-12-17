using System;

/// <summary>
/// Mensagens curtas no ecrã ("Checkpoint", "Uma porta abriu"...). Qualquer script pode chamar
/// GameMessages.Show("..."); o GameMessageFeed do Canvas mostra-as uma de cada vez.
/// </summary>
public static class GameMessages
{
    public static event Action<string> Posted;

    public static void Show(string text)
    {
        if (string.IsNullOrEmpty(text)) return;
        Posted?.Invoke(text);
    }
}
