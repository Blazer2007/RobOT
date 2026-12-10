using System;
using UnityEngine;

/// <summary>
/// Faz de um grupo de requisitos uma IActivationSource: fica ativo quando os requisitos estão
/// cumpridos. É o contrário do ActivationRequirement (que transforma uma fonte num requisito).
/// Serve para ligar "os 3 puzzles estão feitos" a um ActivationTrigger (ex.: parar o timer do nível 2).
/// </summary>
public class RequirementsMetSource : MonoBehaviour, IActivationSource
{
    [SerializeField] private MonoBehaviour[] requirementSources;   // IRequirement (ex.: ActivationRequirement)
    [SerializeField] private GroupMode mode = GroupMode.All;

    private RequirementGroup group;

    public bool IsActive => group != null && group.IsMet;
    public event Action<bool> ActivationChanged;

    private void Awake() => group = RequirementGroupFactory.Create(requirementSources, mode, this);

    private void OnEnable()
    {
        group.Changed += OnGroupChanged;
        group.StartListening();
    }

    private void OnDisable()
    {
        group.StopListening();
        group.Changed -= OnGroupChanged;
    }

    private void OnGroupChanged() => ActivationChanged?.Invoke(group.IsMet);
}
