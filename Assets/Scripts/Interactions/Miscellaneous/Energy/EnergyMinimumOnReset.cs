using UnityEngine;

/// <summary>
/// Evita ficar preso sem energia: ao reiniciar a sala (e, opcionalmente, ao chegar a um checkpoint)
/// a energia sobe até um mínimo. Nunca baixa, e nunca passa do mínimo: para ter mais, só com baterias.
/// Pôr em cada sala (filho do ResetLevelManager), como os outros IResetlable.
/// </summary>
public class EnergyMinimumOnReset : MonoBehaviour, IResetlable
{
    [SerializeField][Range(0f, 1f)] private float minimumRatio = 0.3f;
    [Tooltip("Opcional: checkpoints (IActivationSource) que também repõem o mínimo ao serem alcançados.")]
    [SerializeField] private MonoBehaviour[] checkpoints;

    private bool pending;

    private void OnEnable()
    {
        foreach (MonoBehaviour behaviour in checkpoints)
            if (behaviour is IActivationSource source) source.ActivationChanged += OnCheckpoint;
    }

    private void OnDisable()
    {
        foreach (MonoBehaviour behaviour in checkpoints)
            if (behaviour is IActivationSource source) source.ActivationChanged -= OnCheckpoint;
    }

    public void ResetState() => pending = true;

    // O mínimo aplica-se no fim do frame, depois de todos os reset (as baterias devolvem a energia primeiro)
    private void LateUpdate()
    {
        if (!pending) return;
        pending = false;
        ApplyMinimum();
    }

    private void OnCheckpoint(bool active)
    {
        if (active) ApplyMinimum();
    }

    private void ApplyMinimum()
    {
        foreach (EnergySupply supply in FindObjectsByType<EnergySupply>(FindObjectsSortMode.None))
            supply.Pool.EnsureMinimum(supply.Pool.Max * minimumRatio);
    }
}
