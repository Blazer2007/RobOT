using System;
using UnityEngine;

/// <summary>
/// Faz um GameTimer correr na cena (com Time.deltaTime, por isso pára quando o jogo está em pausa).
/// - É uma IActivationSource: "ativo" quer dizer que o tempo ESGOTOU. Assim um ActivationTrigger
///   executa ações quando acaba (ex.: reiniciar os puzzles) sem este script saber de puzzles.
/// - StopTimer pára sem contar como esgotado (ex.: o jogador concluiu a tempo).
/// - Disarm pára e impede novos arranques até ao ResetState (ex.: depois de concluir, voltar a
///   entrar na zona não pode reativar o timer).
/// - Usado no nível 2; o HUD lê Remaining/IsRunning.
/// </summary>
public class TimerBehaviour : MonoBehaviour, IActivationSource, IResetlable
{
    [SerializeField, Min(0f)] private float duration = 60f; // segundos

    private GameTimer timer;
    private bool disarmed;

    // Criado quando é preciso, para quem o lê antes do Awake (ex.: o HUD) não apanhar null
    private GameTimer Timer => timer ??= new GameTimer(duration);

    public bool IsActive { get; private set; }  // true = o tempo esgotou
    public bool IsRunning => Timer.IsRunning;
    public float Remaining => Timer.Remaining;
    public float Progress => Timer.Progress;
    public float Duration => Timer.Duration;

    public event Action<bool> ActivationChanged;

    private void OnEnable() => Timer.Completed += OnCompleted;

    private void OnDisable() => Timer.Completed -= OnCompleted;

    private void Update() => Timer.Tick(Time.deltaTime);

    // Arranca do zero. Ignorado se já estiver a correr (sair e voltar a entrar na zona não dá tempo
    // extra) ou se estiver desarmado.
    public void StartTimer()
    {
        if (disarmed || Timer.IsRunning) return;

        SetExpired(false);
        Timer.Start();
    }

    // Pára sem esgotar
    public void StopTimer() => Timer.Stop();

    // Pára e não deixa arrancar outra vez até ao ResetState
    public void Disarm()
    {
        disarmed = true;
        Timer.Stop();
    }

    public void ResetState()
    {
        disarmed = false;
        Timer.Reset();
        SetExpired(false);
    }

    private void OnCompleted() => SetExpired(true);

    private void SetExpired(bool expired)
    {
        if (IsActive == expired) return;

        IsActive = expired;
        ActivationChanged?.Invoke(expired);
    }
}
