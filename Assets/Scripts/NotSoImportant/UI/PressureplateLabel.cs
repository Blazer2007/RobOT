using TMPro;
using UnityEngine;

/// <summary>
/// Mostra no mundo "massa atual / massa necessária" de uma placa de pressão (ex.: "2 / 4 kg").
/// Só escuta o evento MassChanged da placa: a placa não sabe que este texto existe.
/// Vai num Canvas em World Space junto da placa (ou num TextMeshPro 3D).
/// </summary>
public class PressureplateLabel : MonoBehaviour
{
    [SerializeField] private PressurePlate plate;
    [SerializeField] private TMP_Text label;
    [SerializeField] private string format = "{0:0.#} / {1:0.#} kg";

    private void OnEnable()
    {
        if (plate == null || label == null) return;

        plate.MassChanged += OnMassChanged;
        OnMassChanged(plate.CurrentMass, plate.RequiredMass); // estado inicial
    }

    private void OnDisable()
    {
        if (plate != null) plate.MassChanged -= OnMassChanged;
    }

    private void OnMassChanged(float current, float required)
    {
        label.text = string.Format(format, current, required);
    }
}
