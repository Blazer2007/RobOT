/// <summary>
/// Um objeto que pode pedir ao InteractHighlighter para NÃO o realçar enquanto está em foco
/// (ex.: já tem outro destaque ligado, para não haver dois brilhos).
/// </summary>
public interface IFocusHighlightGate
{
    bool SuppressFocusHighlight { get; }
}
