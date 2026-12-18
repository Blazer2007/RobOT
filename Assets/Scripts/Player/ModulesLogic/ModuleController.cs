using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Liga o input e o mundo ao ModuleInventory. Uma instância por personagem (Rob e O.T).
/// Pôr em ControllableCharacter.enableWhileControlled, como o PlayerInteractor.
/// Só conhece IModuleInfo e IRobotAbility: não sabe que módulos existem.
/// </summary>

public class ModuleController : MonoBehaviour
{
    [SerializeField] private Camera aimCamera;          // vazio = Camera.main
    [SerializeField] private Transform abilityRoot;     // pai das habilidades instanciadas; vazio = este objeto
    [SerializeField] private float dropDistance = 1.2f; // largar à frente da personagem
    [SerializeField] private float dropHeight = 0.5f;
    [SerializeField] private float holdToDropExtraTime = 0.6f; // segurar Q para largar o extra
    [SerializeField] private KeyCode dropKey = KeyCode.Q;
    [SerializeField] private KeyCode slot1Key = KeyCode.Alpha1;
    [SerializeField] private KeyCode slot2Key = KeyCode.Alpha2;

    // Público para a UI e os requisitos de portas lerem/escutarem (mesmo com o controlador desligado)
    public ModuleInventory Inventory { get; } = new ModuleInventory();

    private readonly Dictionary<IModuleInfo, IRobotAbility> abilities = new Dictionary<IModuleInfo, IRobotAbility>();
    private AbilityContext context;
    private IRobotAbility activeAbility; // habilidade que está a ser mantida com o clique

    private IEnergySupply energy;        // energia a gastar; null = não há sistema de energia no mapa (nada custa)
    private bool energyResolved;
    private float activeDrainPerSecond;  // custo por segundo da habilidade que está a ser mantida

    private bool dropKeyHeld;
    private bool extraDropped;
    private float dropHeldTime;

    private void Awake()
    {
        if (aimCamera == null) aimCamera = Camera.main;
        context = new AbilityContext(gameObject, aimCamera);

        // O inventário pertence a este componente (mesmo tempo de vida): subscrever aqui é seguro.
        Inventory.ModuleAcquired += HandleAcquired;
        Inventory.ModuleDropped += HandleDropped;
        Inventory.SelectionChanged += HandleSelectionChanged;
    }

    private void OnDestroy()
    {
        Inventory.ModuleAcquired -= HandleAcquired;
        Inventory.ModuleDropped -= HandleDropped;
        Inventory.SelectionChanged -= HandleSelectionChanged;
    }

    private void OnDisable()
    {
        ReleaseActive();     // perdeu o controlo (Tab) com o clique premido
        dropKeyHeld = false;
    }

    private void Update()
    {
        if (Time.timeScale == 0f) return; // jogo em pausa

        HandleSelectionInput();
        HandleUseInput();
        HandleAirJumpInput();
        HandleDropInput();
        DrainActive();
    }

    // ---------- Consultas para a UI (a mira) ----------

    public bool HasSelectedAbility =>
        Inventory.SelectedMain != null && abilities.ContainsKey(Inventory.SelectedMain);

    public AbilityTargetState GetSelectedTargetState()
    {
        if (!HasSelectedAbility) return AbilityTargetState.None;

        IRobotAbility ability = abilities[Inventory.SelectedMain];
        if (ability is ITargetFeedback feedback) return feedback.GetTargetState(context);

        return ability.CanUse(context) ? AbilityTargetState.Available : AbilityTargetState.None;
    }

    // Para o tutorial: a habilidade de um módulo (sem a usar) e o contexto de mira atual
    public IRobotAbility GetAbility(IModuleInfo module) => abilities.TryGetValue(module, out IRobotAbility ability) ? ability : null;
    public AbilityContext Context => context;

    // Chamado pelo ModulePickup quando o jogador carrega em E
    public bool TryPickup(ModulePickup pickup)
    {
        Vector3 position = pickup.transform.position;
        Quaternion rotation = pickup.transform.rotation;

        PickupResult result = Inventory.TryPickup(pickup);
        if (!result.Accepted) return false;

        pickup.OnPickedUp();

        // Troca: o módulo antigo fica no sítio de onde saiu o novo
        if (result.Dropped is ModulePickup old)
            old.DropAt(position, rotation);

        return true;
    }

    // ---------- Input ----------

    private void HandleSelectionInput()
    {
        if (Input.GetKeyDown(slot1Key)) Inventory.Select(0);
        if (Input.GetKeyDown(slot2Key)) Inventory.Select(1);
        if (Input.mouseScrollDelta.y != 0f) Inventory.CycleSelection();
    }

    // Módulo extra com ativação AirJump (propulsor): usa-se ao carregar no salto.
    // Se a personagem ainda está no chão, a própria habilidade recusa (CanUse = false).
    private void HandleAirJumpInput()
    {
        if (!Input.GetButtonDown("Jump")) return;

        IModuleInfo extra = Inventory.Extra;
        if (extra is not ModulePickup pickup || pickup.Data.Activation != ModuleActivation.AirJump) return;

        if (abilities.TryGetValue(extra, out IRobotAbility ability) && ability.CanUse(context) && TrySpendUse(pickup.Data))
            ability.Use(context);
    }

    private void HandleUseInput()
    {
        if (Input.GetMouseButtonDown(0))
        {
            IModuleInfo selected = Inventory.SelectedMain;
            if (selected != null
                && abilities.TryGetValue(selected, out IRobotAbility ability)
                && ability.CanUse(context)
                && TryBeginHold(selected))
            {
                ability.Use(context);
                activeAbility = ability;
            }
        }

        if (Input.GetMouseButtonUp(0)) ReleaseActive();
    }

    // Q: larga o principal selecionado. Segurar Q: larga o extra.
    private void HandleDropInput()
    {
        if (Input.GetKeyDown(dropKey))
        {
            dropKeyHeld = true;
            extraDropped = false;
            dropHeldTime = 0f;
        }

        if (!dropKeyHeld) return;

        if (Input.GetKey(dropKey))
        {
            dropHeldTime += Time.unscaledDeltaTime;
            if (!extraDropped && Inventory.Extra != null && dropHeldTime >= holdToDropExtraTime)
            {
                extraDropped = true;
                PlaceInFront(Inventory.DropExtra());
            }
        }

        if (Input.GetKeyUp(dropKey))
        {
            if (!extraDropped) PlaceInFront(Inventory.DropSelectedMain());
            dropKeyHeld = false;
        }
    }

    // ---------- Reações aos eventos do inventário ----------

    private void HandleAcquired(IModuleInfo module)
    {
        if (module is not ModulePickup pickup || pickup.Data.AbilityPrefab == null) return;

        GameObject instance = Instantiate(pickup.Data.AbilityPrefab, abilityRoot != null ? abilityRoot : transform);
        if (instance.TryGetComponent<IRobotAbility>(out IRobotAbility ability))
        {
            ability.Setup(pickup.Data);
            abilities[module] = ability;
        }
        else
        {
            Debug.LogError($"{pickup.Data.name}: o AbilityPrefab não tem nenhum componente IRobotAbility.", this);
            Destroy(instance);
        }
    }

    private void HandleDropped(IModuleInfo module)
    {
        if (!abilities.TryGetValue(module, out IRobotAbility ability)) return;

        if (ability == activeAbility) ReleaseActive();
        abilities.Remove(module);

        if (ability is Component component) Destroy(component.gameObject);
    }

    private void HandleSelectionChanged(int index) => ReleaseActive();

    // ---------- Auxiliares ----------

    private void ReleaseActive()
    {
        activeDrainPerSecond = 0f;
        if (activeAbility == null) return;
        activeAbility.Release();
        activeAbility = null;
    }

    // ---------- Energia ----------

    private IEnergySupply Energy
    {
        get
        {
            if (!energyResolved)
            {
                energy = EnergyLocator.For(gameObject);
                energyResolved = true;
            }
            return energy;
        }
    }

    // Custo por uso (ex.: salto do propulsor). Sem energia suficiente, a habilidade não dispara.
    private bool TrySpendUse(ModuleData data)
    {
        if (Energy == null || data == null || data.EnergyPerUse <= 0f) return true;
        if (Energy.TrySpend(data.EnergyPerUse)) return true;

        Energy.NotifyDenied();
        return false;
    }

    // Habilidades que se mantêm com o clique: pagam o custo de início e depois por segundo (ver DrainActive)
    private bool TryBeginHold(IModuleInfo module)
    {
        activeDrainPerSecond = 0f;
        if (Energy == null || module is not ModulePickup pickup) return true;

        ModuleData data = pickup.Data;
        // Exige energia para pelo menos meio segundo, para não começar e largar logo a seguir
        float minimum = data.EnergyPerUse + data.EnergyPerSecond * 0.5f;
        if (!Energy.CanAfford(minimum) || !Energy.TrySpend(data.EnergyPerUse))
        {
            Energy.NotifyDenied();
            return false;
        }

        activeDrainPerSecond = data.EnergyPerSecond;
        return true;
    }

    // Enquanto se segura (braço, gancho), gasta por segundo. Sem energia, larga o que seguravas.
    private void DrainActive()
    {
        if (activeAbility == null || activeDrainPerSecond <= 0f || Energy == null) return;

        Energy.Drain(activeDrainPerSecond * Time.deltaTime);
        if (Energy.IsEmpty) ReleaseActive();
    }

    private void PlaceInFront(IModuleInfo module)
    {
        if (module is not ModulePickup pickup) return;

        Vector3 position = transform.position + transform.forward * dropDistance + Vector3.up * dropHeight;
        pickup.DropAt(position, pickup.transform.rotation);
    }
}