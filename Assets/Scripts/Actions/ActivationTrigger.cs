using UnityEngine;

/// <summary>
/// Liga uma fonte de ativação (IActivationSource: laser, alavanca, placa, elevador...) a ações (IAction).
/// Quando a fonte ativa executa "On Activated"; quando desativa executa "On Deactivated".
/// Composição pura: a fonte não sabe das ações e as ações não sabem da fonte.
/// Se a fonte souber quem a ativou (IInstigatorProvider), esse instigador é passado às ações.
/// </summary>
public class ActivationTrigger : MonoBehaviour
{
    [SerializeField] private MonoBehaviour source;          // IActivationSource
    [SerializeField] private MonoBehaviour[] onActivated;   // Todas as ações a executar quando a fonte ativa
    [SerializeField] private MonoBehaviour[] onDeactivated; // Todas as ações a executar quando a fonte desativa

    private IActivationSource activationSource;  
    private IAction[] activatedActions;    // Interface para as ações a executar quando a fonte ativa
    private IAction[] deactivatedActions;  // Interface para as ações a executar quando a fonte desativa

    private void Awake()
    {
        activationSource = InterfaceResolver.ResolveOne<IActivationSource>(source);
        if (activationSource == null)
            Debug.LogError($"{name}: a fonte está vazia ou não implementa IActivationSource.", this);

        activatedActions = InterfaceResolver.Resolve<IAction>(onActivated, this);      // Guardar a Interface de cada monobehaviour referenciado no inspetor
        deactivatedActions = InterfaceResolver.Resolve<IAction>(onDeactivated, this);  
    }

    private void OnEnable()
    {
        if (activationSource != null) activationSource.ActivationChanged += OnActivationChanged;
    }

    private void OnDisable()
    {
        if (activationSource != null) activationSource.ActivationChanged -= OnActivationChanged;
    }

    private void OnActivationChanged(bool active)
    {
        Debug.Log($"{name}: fonte {(active ? "ativada" : "desativada")}.", this);
        GameObject instigator = (activationSource as IInstigatorProvider)?.LastInstigator;

        foreach (IAction action in active ? activatedActions : deactivatedActions) // executa as ações correspondentes,
            action.Execute(instigator);
    }
}
