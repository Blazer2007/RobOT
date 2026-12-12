using System;
using UnityEngine;

public class Lever : MonoBehaviour, IInteractable, IActivationSource, IResetlable, IDeactivatable
{
    [SerializeField] private string promptOff = "E - Ligar alavanca"; // prompt para ligar/ativar
    [SerializeField] private string promptOn = "E - Desligar alavanca"; // prompt para desligar/desativar
    [SerializeField] private bool canToggleOff = true;   // false = liga só uma vez
    [SerializeField] private bool startActive; // Começa já ativa?
    [Tooltip("Opcional: requisitos para a poder LIGAR (ex.: um disjuntor que só funciona com o sensor de luz iluminado). Vazio = sem requisitos.")]
    [SerializeField] private MonoBehaviour[] requirementSources;
    [SerializeField] private GroupMode requirementMode = GroupMode.All;
    [SerializeField] private string blockedPrompt = "Está escuro demais"; // prompt com os requisitos por cumprir
    private RequirementGroup requirements; // null = sem requisitos
    private Animator handleAnimator; // Animação da alavanca
    public bool IsActive { get; private set; } // Está ativa?
    public event Action<bool> ActivationChanged; // A ativação mudou

    public string Prompt => !IsActive && !RequirementsMet ? blockedPrompt : IsActive ? promptOn : promptOff; // Troca

    private bool RequirementsMet => requirements == null || requirements.IsMet;

    private void Awake()
    {
        handleAnimator = GetComponent<Animator>();
        IsActive = startActive;
        UpdateVisual();
        if (requirementSources != null && requirementSources.Length > 0)
            requirements = RequirementGroupFactory.Create(requirementSources, requirementMode, this);
    }

    // Sem requisitos cumpridos continua "interagível" para mostrar o blockedPrompt, mas não liga
    public bool CanInteract(GameObject interactor) => !IsActive || canToggleOff;

    public void Interact(GameObject interactor)
    {
        if (!CanInteract(interactor)) return;
        if (!IsActive && !RequirementsMet) return; // ligar exige os requisitos; desligar não
        SetActive(!IsActive);
    }

    public void ResetState() => SetActive(startActive);

    // Desliga a alavanca à força, mesmo com canToggleOff = false
    public void Deactivate() => SetActive(false);

    private void SetActive(bool value)
    {
        if (value == IsActive) return;
        IsActive = value;
        UpdateVisual();
        ActivationChanged?.Invoke(value);
    }

    private void UpdateVisual()
    {
        if (handleAnimator != null)
        {
            handleAnimator.SetBool("Activated", IsActive);
        }

    }
}