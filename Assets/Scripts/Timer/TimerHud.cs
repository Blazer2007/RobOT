using TMPro;
using UnityEngine;

/// <summary>
/// Mostra o tempo que falta de um TimerBehaviour, em mm:ss (arredondado para cima).
/// Com "hideWhenIdle" o texto só aparece enquanto o timer está a correr.
/// </summary>
public class TimerHud : MonoBehaviour
{
    [SerializeField] private TimerBehaviour timer;
    [SerializeField] private TMP_Text label;
    [SerializeField] private bool hideWhenIdle = true;

    private int shownSeconds = -1;   // para só reescrever o texto quando o número muda

    private void Update()
    {
        if (timer == null || label == null) return;

        bool visible = timer.IsRunning || !hideWhenIdle;
        label.enabled = visible;
        if (!visible) return;

        int seconds = Mathf.CeilToInt(timer.Remaining);
        if (seconds == shownSeconds) return;

        shownSeconds = seconds;
        label.text = $"{seconds / 60:00}:{seconds % 60:00}";
    }
}
