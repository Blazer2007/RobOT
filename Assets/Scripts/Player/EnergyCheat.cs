using UnityEngine;

/// <summary>Cheats da energia, para demonstrar tudo: F4 enche e F5 esvazia. Pôr junto do EnergySupply.</summary>
[RequireComponent(typeof(EnergySupply))]
public class EnergyCheat : MonoBehaviour
{
    [SerializeField] private KeyCode fillKey = KeyCode.F4;
    [SerializeField] private KeyCode emptyKey = KeyCode.F5;

    private EnergySupply supply;

    private void Awake() => supply = GetComponent<EnergySupply>();

    private void Update()
    {
        if (Time.timeScale == 0f) return;

        if (Input.GetKeyDown(fillKey)) supply.Pool.Add(supply.Pool.Max);
        if (Input.GetKeyDown(emptyKey)) supply.Pool.Remove(supply.Pool.Max);
    }
}
