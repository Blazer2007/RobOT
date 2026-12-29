using System;
using UnityEngine;

/// <summary>
/// Autoriza o fecho de várias trapdoors ao mesmo tempo: só diz "podem fechar" quando TODOS os detetores
/// têm, nesse momento, as personagens que lhes cabem lá dentro (ex.: o Rob na trapdoor A e o O.T na B).
/// Depois de autorizado fica autorizado até ao reset, para as trapdoors não voltarem a abrir se alguém sair.
/// Cada TrapdoorMover pergunta IsAuthorized; sem este componente no mover, fecha como antes.
/// </summary>
public class MultiTrapdoorShutter : MonoBehaviour, IResetlable, IActivationSource
{
    [SerializeField]
    [Tooltip("Referências aos verificadores de personagens nas trapdoors")]
    private TrapdoorDetector[] trapdoorDetectors;

    public bool IsAuthorized { get; private set; }
    public bool IsActive => IsAuthorized;
    public event Action<bool> ActivationChanged;
    public event Action CanShutAllTrapdoors;

    private void Awake()
    {
        if (trapdoorDetectors == null) trapdoorDetectors = new TrapdoorDetector[0];
        if (trapdoorDetectors.Length == 0)
            Debug.LogError($"{name}: sem TrapdoorDetectors, as trapdoors nunca vão fechar.", this);
    }

    private void OnEnable()
    {
        foreach (TrapdoorDetector detector in trapdoorDetectors)
            if (detector != null) detector.TrappedChanged += Evaluate;
    }

    private void OnDisable()
    {
        foreach (TrapdoorDetector detector in trapdoorDetectors)
            if (detector != null) detector.TrappedChanged -= Evaluate;
    }

    private void Evaluate()
    {
        if (IsAuthorized) return;

        foreach (TrapdoorDetector detector in trapdoorDetectors)
            if (detector == null || !detector.IsTrapped) return;

        IsAuthorized = true;
        ActivationChanged?.Invoke(true);
        CanShutAllTrapdoors?.Invoke();
    }

    public void ResetState()
    {
        if (!IsAuthorized) return;

        IsAuthorized = false;
        ActivationChanged?.Invoke(false);
    }
}