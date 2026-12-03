using UnityEngine;

/// <summary>
/// Liga/desliga IActivatable (ventoinhas, lasers...) consoante um grupo de requisitos.
/// Estado, não evento: enquanto os requisitos estão cumpridos os alvos ficam ligados
/// (ou desligados, com "Invert"). Ex.: ventoinha desligada enquanto a placa estiver pressionada.
/// Mesmo padrão do RequirementAnimatorDriver, mas o "efeito" é ligar/desligar em vez de animar.
/// </summary>
public class RequirementActivator : MonoBehaviour, IResetlable
{
    [SerializeField] private MonoBehaviour[] requirementSources;
    [SerializeField] private GroupMode mode = GroupMode.All;
    [SerializeField] private bool invert; // true = alvos ligados enquanto os requisitos NÃO estão cumpridos
    [SerializeField] private MonoBehaviour[] targets; // IActivatable

    private RequirementGroup group;
    private IActivatable[] activatables;

    private void Awake()
    {
        group = RequirementGroupFactory.Create(requirementSources, mode, this);
        activatables = InterfaceResolver.Resolve<IActivatable>(targets, this);
    }

    private void OnEnable()
    {
        group.Changed += Apply;
        group.StartListening();
        Apply(); // estado inicial
    }

    private void OnDisable()
    {
        group.StopListening();
        group.Changed -= Apply;
    }

    public void ResetState() => Apply();

    private void Apply()
    {
        bool on = group.IsMet != invert;

        foreach (IActivatable activatable in activatables)
            activatable.SetOn(on);
    }
}
