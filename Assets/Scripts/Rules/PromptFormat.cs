// Formata o texto de interação para o ecrã.
// "E - Ligar alavanca" -> "<b>[E]</b> Ligar alavanca" (tecla em destaque).
// Um texto que não começa por "E - " é um aviso de bloqueio (ex.: "Está escuro demais", "Sem energia"):
// fica igual e blocked = true, para a UI o mostrar a vermelho.
public static class PromptFormat
{
    private const string KeyPrefix = "E - ";

    public static string Format(string prompt, out bool blocked)
    {
        if (string.IsNullOrEmpty(prompt))
        {
            blocked = false;
            return "";
        }
        if (prompt.StartsWith(KeyPrefix))
        {
            blocked = false;
            return "<b>[E]</b> " + prompt.Substring(KeyPrefix.Length);
        }
        blocked = true;
        return prompt;
    }
}
