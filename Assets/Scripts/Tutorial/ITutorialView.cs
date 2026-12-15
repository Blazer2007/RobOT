/// <summary>
/// O que o tutorial precisa de um ecrã: mostrar um passo, a barra dos passos de "manter" e esconder.
/// O ModuleTutorial só conhece isto, por isso a interface visual pode ser trocada sem lhe mexer.
/// </summary>
public interface ITutorialView
{
    void Show(string title, string instruction, int stepIndex, int stepCount);
    void SetHoldProgress(float normalized);
    void Hide();
}
