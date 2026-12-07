using UnityEngine;

/// <summary>
/// Ação: arranca um TimerBehaviour (ex.: ao entrar na primeira sala de puzzle do nível 2).
/// </summary>
public class StartTimerAction : MonoBehaviour, IAction
{
    [SerializeField] private TimerBehaviour timer;

    public void Execute(GameObject instigator)
    {
        if (timer == null)
        {
            Debug.LogWarning($"{name}: sem TimerBehaviour.", this);
            return;
        }

        timer.StartTimer();
    }
}
