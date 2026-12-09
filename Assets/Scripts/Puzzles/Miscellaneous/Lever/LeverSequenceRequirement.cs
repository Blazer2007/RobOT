using System;
using UnityEngine;

/// <summary>
/// Requisito cumprido quando as alavancas são ligadas pela ordem definida no Inspector.
/// Se o jogador falha, as alavancas são desligadas e a sequência recomeça.
/// </summary>
public class LeverSequenceRequirement : MonoBehaviour, IRequirement, IResetlable
{
    [SerializeField] private MonoBehaviour[] leverSources;   // as 6 alavancas 
    [SerializeField] private int[] correctOrder;             // ordem correta das alavancas

    private IActivationSource[] levers; 
    private int currentStep;
    private bool solved;
    private bool resetting; // evita reagir aos eventos que nós próprios provocamos ao desligar as alavancas

    public bool IsMet => solved;
    public event Action Changed;

    private void Awake()
    {
        levers = InterfaceResolver.Resolve<IActivationSource>(leverSources, this);
    }

    private void OnEnable()
    {
        foreach (IActivationSource lever in levers)
            lever.ActivationChanged += OnLeverChanged;
    }

    private void OnDisable()
    {
        foreach (IActivationSource lever in levers)
            lever.ActivationChanged -= OnLeverChanged;
    }

    private void OnLeverChanged(bool active)
    {
        if (resetting || solved || !active) return;

        // descobrir qual foi a alavanca que acabou de ser ligada
        int pulled = -1;
        for (int i = 0; i < levers.Length; i++)
        {
            if (levers[i].IsActive && !IsAlreadyCounted(i))
            {
                pulled = i;
                break;
            }
        }

        if (pulled == correctOrder[currentStep])
        {
            currentStep++;
            if (currentStep >= correctOrder.Length)
            {
                solved = true;
                Changed?.Invoke();
            }
        }
        else
        {
            ResetSequence();
        }
    }

    // uma alavanca já contada é uma das que estão em correctOrder antes do passo atual
    private bool IsAlreadyCounted(int index)
    {
        for (int i = 0; i < currentStep; i++)
            if (correctOrder[i] == index) return true;
        return false;
    }

    private void ResetSequence()
    {
        resetting = true;
        foreach (MonoBehaviour source in leverSources)
        {
            IDeactivatable lever = source.GetComponent<IDeactivatable>();
            if (lever != null) lever.Deactivate();
        }
        resetting = false;
        currentStep = 0;
    }

    public void ResetState()
    {
        ResetSequence();
        bool wasSolved = solved;
        solved = false;
        if (wasSolved) Changed?.Invoke();
    }
}