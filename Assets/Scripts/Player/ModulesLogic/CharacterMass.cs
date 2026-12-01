using System;
using UnityEngine;

/// <summary>
/// Faz a massa do Rigidbody da personagem refletir o peso dos módulos que leva.
/// massa = massa base (a do Rigidbody no prefab) + ModuleInventory.TotalMass.
///
/// SRP: só traduz "peso do inventário" em "massa física". O ModuleController não sabe
/// de massas e a PressurePlate não sabe de módulos: lê o Rigidbody como sempre.
///
/// A massa é sempre calculada de forma absoluta (base + total atual), nunca com += ou -=,
/// por isso apanhar e largar vezes sem conta não acumula erros.
///
/// Pôr no mesmo GameObject do Rigidbody (Rob e O.T). Fica sempre ativo (NÃO o pôr em
/// enableWhileControlled), para o peso se manter mesmo quando a personagem não está controlada.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class CharacterMass : MonoBehaviour
{
    [SerializeField] private ModuleController modules; // vazio = procura neste objeto ou nos filhos

    private Rigidbody body;
    private ModuleInventory inventory;

    public float BaseMass { get; private set; }

    // Para a UI (ex.: mostrar o peso) ou outros sistemas reagirem sem conhecerem esta classe por dentro.
    public event Action<float> MassChanged;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        BaseMass = body.mass; // a massa do prefab é a massa "sem módulos"

        if (modules == null) modules = GetComponentInChildren<ModuleController>();
        if (modules == null)
            Debug.LogWarning($"{name}: CharacterMass não encontrou um ModuleController.", this);
    }

    // O inventário existe desde a construção do ModuleController, por isso já está disponível aqui.
    private void OnEnable()
    {
        if (modules == null) return;

        inventory = modules.Inventory;
        inventory.ModuleAcquired += OnInventoryChanged;
        inventory.ModuleDropped += OnInventoryChanged;
        Recalculate();
    }

    private void OnDisable()
    {
        if (inventory == null) return;

        inventory.ModuleAcquired -= OnInventoryChanged;
        inventory.ModuleDropped -= OnInventoryChanged;
        inventory = null;
    }

    private void OnInventoryChanged(IModuleInfo module) => Recalculate();

    private void Recalculate()
    {
        float total = BaseMass + inventory.TotalMass;
        if (Mathf.Approximately(body.mass, total)) return;

        body.mass = total;
        MassChanged?.Invoke(total);
    }
}
