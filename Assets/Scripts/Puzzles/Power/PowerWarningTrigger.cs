using UnityEngine;

/// <summary>
/// Aviso antes do apagão: quando uma personagem entra no trigger pela primeira vez,
/// as luzes piscam uns segundos e o O.T faz o som de bateria fraca. Só acontece uma vez.
/// </summary>
[RequireComponent(typeof(Collider))]
public class PowerWarningTrigger : MonoBehaviour
{
    [SerializeField] private LabPowerLights lights;
    [SerializeField] private float flickerDuration = 2.5f;
    [Tooltip("AudioSource no O.T com o som de bateria fraca (opcional).")]
    [SerializeField] private AudioSource otLowBattery;

    private bool done;

    private void Reset() => GetComponent<Collider>().isTrigger = true;

    private void OnTriggerEnter(Collider other)
    {
        if (done || other.GetComponentInParent<ControllableCharacter>() == null) return;
        done = true;

        if (lights != null) lights.Flicker(flickerDuration);
        if (otLowBattery != null && otLowBattery.clip != null) otLowBattery.Play();
    }
}
