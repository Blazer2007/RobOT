using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Em que passo do tutorial vai o jogador. Lógica pura: quem a usa lê o input e entrega-lho em Tick,
/// por isso testa-se sem cena (ver TutorialProgressTests).
/// </summary>
public class TutorialProgress
{
    private readonly IReadOnlyList<TutorialStep> steps;
    private float held;

    public TutorialProgress(IReadOnlyList<TutorialStep> steps) => this.steps = steps ?? new TutorialStep[0];

    public int Index { get; private set; }
    public int Count => steps.Count;
    public bool IsFinished => Index >= steps.Count;
    public TutorialStep Current => steps[Index];

    // Para a barra dos passos de "manter" (0 se o passo é só carregar)
    public float HoldProgress => IsFinished || Current.HoldSeconds <= 0f ? 0f : Mathf.Clamp01(held / Current.HoldSeconds);

    // Só tecla (passos antigos)
    public bool Tick(bool pressedThisFrame, bool isHeld, float deltaTime) => Tick(pressedThisFrame, isHeld, false, deltaTime);

    // pressedThisFrame / isHeld: estado da tecla do passo atual. probe: estado da habilidade (ver Completion).
    // Devolve true se avançou de passo.
    public bool Tick(bool pressedThisFrame, bool isHeld, bool probe, float deltaTime)
    {
        if (IsFinished) return false;

        bool started, active; // started = acabou de acontecer; active = está a acontecer agora
        switch (Current.Completion)
        {
            case TutorialCompletion.Probe:
                started = active = probe;
                break;
            case TutorialCompletion.KeyWhileProbe:
                started = pressedThisFrame && probe;
                active = isHeld && probe;
                break;
            default:
                started = pressedThisFrame;
                active = isHeld;
                break;
        }

        bool done;
        if (Current.HoldSeconds > 0f)
        {
            held = active ? held + deltaTime : 0f; // largar a meio recomeça
            done = held >= Current.HoldSeconds;
        }
        else done = started;

        if (!done) return false;

        Index++;
        held = 0f;
        return true;
    }

    public void Skip() => Index = steps.Count;
}