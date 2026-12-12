using UnityEngine;

/// <summary>
/// Religa a energia do laboratório quando uma fonte ativa (ex.: a alavanca principal do quadro elétrico).
/// Só liga: depois de religada, a energia fica.
/// </summary>
public class LabPowerSwitch : MonoBehaviour
{
    [SerializeField] private LabPower power;
    [Tooltip("Vazio = a IActivationSource deste objeto (ex.: a Lever).")]
    [SerializeField] private MonoBehaviour sourceBehaviour;

    private IActivationSource source;

    private void Awake()
    {
        source = sourceBehaviour != null ? sourceBehaviour as IActivationSource : GetComponent<IActivationSource>();
        if (power == null) power = FindFirstObjectByType<LabPower>();
        if (source == null || power == null) Debug.LogError($"{name}: falta a fonte ou o LabPower.", this);
    }

    private void OnEnable()
    {
        if (source != null) source.ActivationChanged += OnChanged;
    }

    private void OnDisable()
    {
        if (source != null) source.ActivationChanged -= OnChanged;
    }

    private void OnChanged(bool active)
    {
        if (active && power != null) power.SetPowered(true);
    }
}
