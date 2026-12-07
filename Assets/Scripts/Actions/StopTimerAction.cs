using UnityEngine;

/// <summary>
/// Ação: pára um TimerBehaviour a tempo (ex.: os 3 puzzles do nível 2 ficaram concluídos).
/// Desarma-o, para voltar a entrar na zona não o fazer arrancar outra vez.
/// </summary>
public class StopTimerAction : MonoBehaviour, IAction
{
    [SerializeField] private TimerBehaviour timer;

    public void Execute(GameObject instigator)
    {
        if (timer == null)
        {
            Debug.LogWarning($"{name}: sem TimerBehaviour.", this);
            return;
        }

        timer.Disarm();
    }
}
