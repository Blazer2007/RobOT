using UnityEngine;

/// <summary>
/// Liga e desliga IActivatable (lasers, ventoinhas...) sozinho, em ciclo: "onDuration" ligado,
/// "offDuration" desligado. Com "startDelay" vários TimedActivator ficam desfasados
/// (ex.: dois lasers seguidos que piscam ao contrário um do outro).
/// Os alvos não sabem que é um temporizador: só recebem SetOn.
/// </summary>
public class TimedActivator : MonoBehaviour, IResetlable
{
    [SerializeField] private MonoBehaviour[] targets;                   // IActivatable
    [SerializeField, Min(0.05f)] private float onDuration = 1.5f;      // segundos ligado
    [SerializeField, Min(0.05f)] private float offDuration = 1.5f;     // segundos desligado
    [SerializeField, Min(0f)] private float startDelay;                // desfasamento dentro do ciclo

    private IActivatable[] activatables;
    private float startTime;
    private bool isOn;

    private void Awake() => activatables = InterfaceResolver.Resolve<IActivatable>(targets, this);

    private void OnEnable() => ResetState();

    public void ResetState()
    {
        startTime = Time.time;
        Apply(ShouldBeOn(), force: true);
    }

    private void Update() => Apply(ShouldBeOn(), force: false);

    private bool ShouldBeOn()
    {
        float phase = Mathf.Repeat(Time.time - startTime + startDelay, onDuration + offDuration);
        return phase < onDuration;
    }

    private void Apply(bool on, bool force)
    {
        if (!force && on == isOn) return;
        isOn = on;
        foreach (IActivatable activatable in activatables) activatable.SetOn(on);
    }
}
