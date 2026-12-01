using System;
using UnityEngine;

/// <summary>
/// Placa de pressão por peso. Usa um MassSensor para somar a massa (Rigidbody.mass) de tudo o
/// que está em cima e ativa quando o total chega a requiredMass. Exemplo com requiredMass = 2:
///   Rob (1)             -> inativa
///   Rob + O.T (1 + 1)   -> ativa
///   Rob + caixa leve    -> ativa (se a caixa pesar >= 1)
/// A massa das caixas vem do ObjectMaterial (densidade x volume), por isso o tamanho e o
/// material da caixa decidem se chega. Uma caixa agarrada pelo braço levita e não pesa.
///
/// A placa só trata do que é dela: configurar o sensor, a animação e reemitir os eventos
/// (a UI e as portas continuam a ligar-se à placa como antes).
/// </summary>
[RequireComponent(typeof(MassSensor))]
public class PressurePlate : MonoBehaviour, IActivationSource, IResetlable
{
    [SerializeField] private LayerMask activators = ~0;
    [SerializeField][Range(0.5f, 10f)] private float requiredMass = 1f; // massa total mínima para ativar

    private Animator animator;
    private MassSensor sensor;

    public bool IsActive => sensor != null && sensor.IsActive;
    public float CurrentMass => sensor != null ? sensor.CurrentMass : 0f;
    public float RequiredMass => requiredMass;

    public event Action<bool> ActivationChanged;
    public event Action<float, float> MassChanged; // (massa atual, massa necessária), só quando a soma muda

    private void Awake()
    {
        TryGetComponent(out animator);

        // Instâncias antigas do prefab ainda não têm o MassSensor: cria-o aqui.
        if (!TryGetComponent(out sensor)) sensor = gameObject.AddComponent<MassSensor>();
        sensor.Configure(activators, requiredMass);
    }

    private void OnEnable()
    {
        sensor.MassChanged += OnSensorMassChanged;
        sensor.ActivationChanged += OnSensorActivationChanged;
    }

    private void OnDisable()
    {
        if (sensor == null) return;

        sensor.MassChanged -= OnSensorMassChanged;
        sensor.ActivationChanged -= OnSensorActivationChanged;
    }

    public void ResetState() => sensor.Refresh();

    private void OnSensorMassChanged(float current, float required) => MassChanged?.Invoke(current, required);

    private void OnSensorActivationChanged(bool active)
    {
        ActivationChanged?.Invoke(active);
        if (animator != null) animator.SetBool("Activated", active);
    }
}