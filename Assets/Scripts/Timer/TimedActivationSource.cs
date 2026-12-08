using System;
using UnityEngine;

public enum TimedMode
{
    WhenDeactivated,  // placa: o tempo começa quando a fonte DESATIVA (sair de cima da placa)
    WhenActivated     // alavanca: o tempo começa quando a fonte ATIVA; quando acaba, desliga-a
}

/// <summary>
/// Envolve uma fonte de ativação (placa, alavanca...) e acrescenta-lhe um tempo, sem mexer nela.
/// As portas e requisitos apontam para este componente em vez de apontarem para a placa/alavanca.
/// - WhenDeactivated (placa): fica ativo enquanto a placa está pisada e mais "duration" segundos
///   depois de sair. Voltar a pisar antes do fim cancela a contagem.
/// - WhenActivated (alavanca): fica ativo "duration" segundos depois de a alavanca ser ligada;
///   no fim desliga-a (IDeactivatable). Se a desligarem antes, a contagem pára.
/// Pôr este componente num GameObject à parte da fonte, senão um ActivationRequirement que
/// aponte para o objeto pode apanhar a fonte original em vez deste.
/// </summary>
public class TimedActivationSource : MonoBehaviour, IActivationSource, IInstigatorProvider, IResetlable
{
    [SerializeField] private MonoBehaviour source;   // IActivationSource (placa, alavanca...)
    [SerializeField] private TimedMode mode = TimedMode.WhenDeactivated;
    [SerializeField, Min(0f)] private float duration = 5f; // segundos

    private IActivationSource activationSource;
    private IDeactivatable deactivatable;   // só é preciso no modo WhenActivated
    private GameTimer timer;

    public bool IsActive { get; private set; }
    public event Action<bool> ActivationChanged;

    public float Remaining => Timer.Remaining;
    public bool IsTimerRunning => Timer.IsRunning;
    public GameObject LastInstigator => (activationSource as IInstigatorProvider)?.LastInstigator;

    private GameTimer Timer => timer ??= new GameTimer(duration);

    private void Awake()
    {
        activationSource = InterfaceResolver.ResolveOne<IActivationSource>(source); 
        if (activationSource == null)
            Debug.LogError($"{name}: a fonte está vazia ou não implementa IActivationSource.", this);

        deactivatable = InterfaceResolver.ResolveOne<IDeactivatable>(source); 
        if (mode == TimedMode.WhenActivated && deactivatable == null)
            Debug.LogError($"{name}: no modo WhenActivated a fonte tem de implementar IDeactivatable.", this);

        if (source != null && source.gameObject == gameObject)
            Debug.LogWarning($"{name}: põe o TimedActivationSource num GameObject à parte da fonte.", this);
    }

    private void OnEnable()
    {
        Timer.Completed += OnTimerCompleted;
        if (activationSource != null) activationSource.ActivationChanged += OnSourceChanged;
        Sync();
    }
    
    private void OnDisable()
    {
        Timer.Completed -= OnTimerCompleted;
        if (activationSource != null) activationSource.ActivationChanged -= OnSourceChanged;
    }

    // A fonte pode só ter feito o Awake (ex.: Lever com startActive) depois do nosso OnEnable
    private void Start() => Sync();

    private void Update() => Timer.Tick(Time.deltaTime);

    // Alinha o estado com a fonte e pára qualquer contagem
    // (dá o mesmo resultado quer corra antes quer depois do reset da própria fonte)
    public void ResetState() => Sync();

    private void Sync()
    {
        Timer.Reset();
        bool sourceActive = activationSource != null && activationSource.IsActive; 

        if (mode == TimedMode.WhenActivated && sourceActive) Timer.Start();
        Apply(sourceActive);
    }

    private void OnSourceChanged(bool active)
    {
        if (mode == TimedMode.WhenDeactivated)
        {
            if (active)
            {
                Timer.Stop();      // voltou a pisar: cancela a contagem
                Apply(true);
            }
            else if (IsActive)
            {
                Timer.Start();     // saiu: continua ativo até o tempo acabar
            }
        }
        else
        {
            if (active)
            {
                Timer.Start();
                Apply(true);
            }
            else
            {
                Timer.Stop();      // desligaram à mão: não há nada para desligar no fim
                Apply(false);
            }
        }
    }

    private void OnTimerCompleted()
    {
        Apply(false);
        // Primeiro assumimos "inativo", depois desligamos a fonte: o evento que ela devolve já não muda nada
        if (mode == TimedMode.WhenActivated) deactivatable?.Deactivate();
    }
    
    private void Apply(bool active)
    {
        if (IsActive == active) return;

        IsActive = active;
        ActivationChanged?.Invoke(active);
    }
}
