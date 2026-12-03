using System;

/// <summary>
/// Lógica pura do piso que cede (sem Unity, testável em EditMode).
/// Com sobrecarga durante warningTime segundos, cede; se a carga baixar antes disso, o aviso
/// recomeça do zero; depois de ceder, volta a subir assim que deixa de haver sobrecarga.
/// </summary>
public sealed class CollapseTracker
{
    private readonly float warningTime;
    private float overloadedFor;

    public bool IsCollapsed { get; private set; }

    // 0 = sem aviso, 1 = prestes a ceder
    public float WarningProgress =>
        warningTime <= 0f ? (IsCollapsed ? 1f : 0f) : Math.Min(overloadedFor / warningTime, 1f);

    public CollapseTracker(float warningTime) => this.warningTime = Math.Max(0f, warningTime);

    // Chamar a cada passo de física. Devolve se o piso deve estar cedido.
    public bool Tick(bool overloaded, float deltaTime)
    {
        if (!overloaded)
        {
            Reset();
            return false;
        }

        overloadedFor += deltaTime;
        if (overloadedFor >= warningTime) IsCollapsed = true;
        return IsCollapsed;
    }

    public void Reset()
    {
        overloadedFor = 0f;
        IsCollapsed = false;
    }
}
