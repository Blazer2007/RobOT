using System;

/// <summary>
/// Temporizador em C# puro (sem Unity, testável em EditMode), à imagem do CollapseTracker.
/// Quem o usa chama Tick(deltaTime) e escuta Completed; não sabe nada de alavancas nem de placas.
/// - Único: completa uma vez e pára. Repetido: completa a cada "duration" segundos.
/// - Duração 0 (ou negativa): completa no primeiro Tick.
/// - Stop mantém o tempo decorrido (bom para mostrar o que sobrou); Reset volta ao zero.
/// </summary>
public sealed class GameTimer
{
    private float elapsed;
    private bool completed; // só serve para o Progress de um timer único

    public float Duration { get; }
    public bool Repeating { get; }
    public bool IsRunning { get; private set; }

    public event Action Completed;

    // Segundos que faltam (a Duration antes de começar, 0 depois de completar)
    public float Remaining => Math.Max(0f, Duration - elapsed);

    // 0 = no início, 1 = completo
    public float Progress =>
        Duration <= 0f ? (completed ? 1f : 0f) : Math.Min(elapsed / Duration, 1f);

    public GameTimer(float duration, bool repeating = false)
    {
        Duration = Math.Max(0f, duration);
        Repeating = repeating;
    }

    // Recomeça do zero e fica a correr
    public void Start()
    {
        elapsed = 0f;
        completed = false;
        IsRunning = true;
    }

    // Pára e guarda o tempo decorrido
    public void Stop() => IsRunning = false;

    // Pára e volta ao zero
    public void Reset()
    {
        elapsed = 0f;
        completed = false;
        IsRunning = false;
    }

    // Chamar a cada frame (ou passo de física). Não faz nada se estiver parado.
    public void Tick(float deltaTime)
    {
        if (!IsRunning) return;

        elapsed += Math.Max(0f, deltaTime);

        if (Duration <= 0f)
        {
            elapsed = 0f;
            Finish();
            return;
        }

        if (Repeating)
        {
            // Um Completed por cada ciclo; se alguém fizer Stop dentro do evento, pára aqui
            while (IsRunning && elapsed >= Duration)
            {
                elapsed -= Duration;
                Completed?.Invoke();
            }
        }
        else if (elapsed >= Duration)
        {
            elapsed = Duration;
            Finish();
        }
    }

    // Atualiza o estado ANTES de avisar, para quem escuta poder fazer Start() de novo
    private void Finish()
    {
        completed = true;
        if (!Repeating) IsRunning = false;
        Completed?.Invoke();
    }
}
