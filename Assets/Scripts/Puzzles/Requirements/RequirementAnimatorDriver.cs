using UnityEngine;

/// <summary>
/// Liga requisitos a um parâmetro bool de um Animator: o bool fica true enquanto o grupo
/// de requisitos estiver cumprido. Não move nada (isso é com a Door / ElevatorMover) e não
/// conhece nenhuma classe concreta: reutilizável em qualquer objeto animado.
/// Stay Open: os requisitos só abrem, nunca fecham. Quem fecha é o "Close While Active"
/// (ex.: o ElevatorMover, para a cabine fechar quando parte) ou o reset.
/// </summary>
public class RequirementAnimatorDriver : MonoBehaviour, IResetlable
{
    [SerializeField] private MonoBehaviour[] requirementSources;
    [SerializeField] private GroupMode mode = GroupMode.All;
    [SerializeField] private Animator animator;              // vazio = procura neste objeto ou nos filhos
    [SerializeField] private string boolParameter = "IsOpen";
    [SerializeField] private bool stayOpen = false;          // como na Door: depois de abrir, os requisitos já não fecham
    [SerializeField] private MonoBehaviour closeWhileActive; // opcional (IActivationSource): fecha enquanto estiver ativo

    private RequirementGroup group;
    private IActivationSource closeSource;
    private int parameterHash;

    private void Awake()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>();
        parameterHash = Animator.StringToHash(boolParameter);
        group = RequirementGroupFactory.Create(requirementSources, mode, this);

        closeSource = closeWhileActive as IActivationSource;
        if (closeWhileActive != null && closeSource == null)
            Debug.LogError($"{name}: {closeWhileActive.GetType().Name} não implementa IActivationSource.", this);
    }

    private void OnEnable()
    {
        group.Changed += Apply;
        group.StartListening();
        if (closeSource != null) closeSource.ActivationChanged += OnCloseSourceChanged;
        Apply(); // estado inicial
    }

    private void OnDisable()
    {
        if (closeSource != null) closeSource.ActivationChanged -= OnCloseSourceChanged;
        group.StopListening();
        group.Changed -= Apply;
    }

    public void ResetState()
    {
        if (animator != null) animator.SetBool(parameterHash, false); // limpa o "ficou aberto"
        Apply();
    }

    private void OnCloseSourceChanged(bool active)
    {
        if (active && animator != null) animator.SetBool(parameterHash, false); // partiu: fecha a cabine
    }

    private void Apply()
    {
        if (animator == null) return;
        if (closeSource != null && closeSource.IsActive) return;   // em viagem: fica fechada
        if (stayOpen && !group.IsMet) return;                      // só abre, nunca fecha

        animator.SetBool(parameterHash, group.IsMet);
    }
}