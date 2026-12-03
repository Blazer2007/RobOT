using System;
using UnityEngine;

/// <summary>
/// Capacidade máxima da cabine do elevador. Usa um MassSensor no trigger da cabine (o mesmo
/// objeto do CheckPlayerCount) e cumpre IRequirement: IsMet = "pode partir" (sem sobrecarga).
/// O ElevatorMover recebe este requisito sem saber que é um peso (DIP): só pergunta IsMet.
/// Uma carga exatamente igual ao limite ainda é aceite. Uma caixa agarrada pelo braço não conta.
/// </summary>
public class ElevatorLoadLimit : MonoBehaviour, IRequirement
{
    [SerializeField] private LayerMask activators = ~0;
    [SerializeField][Min(0.1f)] private float maxMass = 4.5f; // massa máxima dentro da cabine

    private MassSensor sensor;

    public bool IsMet => sensor == null || !sensor.IsActive; // cumprido = não está sobrecarregado
    public float CurrentMass => sensor != null ? sensor.CurrentMass : 0f;
    public float MaxMass => maxMass;

    public event Action Changed;

    private void Awake()
    {
        if (!TryGetComponent(out sensor)) sensor = gameObject.AddComponent<MassSensor>();
        sensor.Configure(activators, new ExceedsMassRule(maxMass));
    }

    private void OnEnable() => sensor.ActivationChanged += OnOverloadChanged;

    private void OnDisable()
    {
        if (sensor != null) sensor.ActivationChanged -= OnOverloadChanged;
    }

    private void OnOverloadChanged(bool overloaded) => Changed?.Invoke();
}
