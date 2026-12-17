using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Painel único da estação: em cima o que a personagem leva (com "Guardar"), em baixo o que está no
/// armazém (com "Levantar"). Pausa o jogo enquanto está aberto. Fecha com E (na estação), Esc,
/// o botão "Fechar" ou ao trocar de personagem.
///
/// A INTERFACE PODE SER TUA: arrasta para os campos abaixo os objetos de uma UI que tenhas feito.
/// Se os campos estiverem vazios, a UI é criada por código. Para partir de uma UI já feita e
/// editá-la à mão: menu de contexto do componente (os três pontinhos) -> "Gerar UI editável".
/// O painel só apresenta e encaminha: as regras estão no ModuleStorage e no ModuleInventory.
/// </summary>
public class ModuleStationPanel : MonoBehaviour
{
    private static readonly Color Backdrop = new Color(0f, 0f, 0f, 0.6f);
    private static readonly Color PanelColor = new Color(0.10f, 0.12f, 0.15f, 0.97f);
    private static readonly Color ButtonColor = new Color(0.20f, 0.45f, 0.65f, 1f);
    private static readonly Color Muted = new Color(1f, 1f, 1f, 0.55f);
    [Header("UI (opcional): vazio = criada por código")]
    [SerializeField] private GameObject canvasRoot;             // o objeto que se liga e desliga (ex.: o Canvas)
    [SerializeField] private TMP_Text titleText;                // opcional
    [SerializeField] private TMP_Text weightText;               // opcional
    [SerializeField] private TMP_Text energyText;               // opcional
    [SerializeField] private RectTransform carryingList;        // onde entram as linhas do que a personagem leva
    [SerializeField] private RectTransform storedList;          // onde entram as linhas do armazém
    [SerializeField] private Button closeButton;                // opcional
    [SerializeField] private ModuleStationRow rowTemplate;      // molde de uma linha (objeto da cena desativado ou prefab)

    [Header("Textos")]
    [SerializeField] private string titleFormat = "Estação de módulos  -  {0}";           // {0} = personagem
    [SerializeField] private string weightFormat = "Peso transportado: {0:0.##} kg";      // {0} = peso
    [SerializeField] private string energyFormat = "Energia: {0:0}/{1:0}  (cada operação gasta {2:0.##})";
    [SerializeField] private string noEnergyFormat = "Sem energia: {0:0}/{1:0}  (cada operação gasta {2:0.##})";
    [SerializeField] private string mainSlotLabel = "Principal";                          // vira "Principal 1", "Principal 2"
    [SerializeField] private string extraSlotLabel = "Extra";
    [SerializeField] private string emptySlotText = "(vazio)";
    [SerializeField] private string emptyStorageText = "O armazém está vazio.";
    [SerializeField] private string depositText = "Guardar";
    [SerializeField] private string withdrawText = "Levantar";

    [Header("Cores do texto")]
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color mutedColor = new Color(1f, 1f, 1f, 0.55f);
    [SerializeField] private Color noEnergyColor = new Color(1f, 0.45f, 0.4f, 1f);

    private ModuleStorage storage;
    private ModuleInventory inventory;
    private ModuleController controller;
    private IEnergySupply supply;   // null = sem sistema de energia
    private float energyCost;
    private bool canPay = true;
    private Vector3 outputPosition;
    private Quaternion outputRotation;
    private float previousTimeScale = 1f;
    private bool closeWired;

    public bool IsOpen { get; private set; }

    public static ModuleStationPanel GetOrCreate()
    {
        ModuleStationPanel existing = FindFirstObjectByType<ModuleStationPanel>(FindObjectsInactive.Include);
        return existing != null ? existing : new GameObject("ModuleStationPanel").AddComponent<ModuleStationPanel>();
    }

    private void Awake()
    {
        if (canvasRoot != null) canvasRoot.SetActive(false); // a UI editável vê-se no editor, mas começa escondida
    }

    // ---------- Abrir / fechar ----------

    public void Open(ModuleStorage moduleStorage, ModuleController user, Vector3 outputPos, Quaternion outputRot, IEnergySupply energySupply, float operationCost)
    {
        if (IsOpen) return;

        EnsureBuilt();

        storage = moduleStorage;
        controller = user;
        inventory = user.Inventory;
        outputPosition = outputPos;
        outputRotation = outputRot;
        supply = energySupply;
        energyCost = operationCost;

        storage.ModuleStored += OnChanged;
        storage.ModuleWithdrawn += OnChanged;
        inventory.ModuleAcquired += OnChanged;
        inventory.ModuleDropped += OnChanged;
        if (supply != null) supply.Changed += OnEnergyChanged;

        IsOpen = true;
        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        ModalUi.Open();

        canvasRoot.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Refresh();
    }

    public void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;

        storage.ModuleStored -= OnChanged;
        storage.ModuleWithdrawn -= OnChanged;
        inventory.ModuleAcquired -= OnChanged;
        inventory.ModuleDropped -= OnChanged;
        if (supply != null) supply.Changed -= OnEnergyChanged;

        storage = null;
        inventory = null;
        controller = null;
        supply = null;

        canvasRoot.SetActive(false);
        Time.timeScale = previousTimeScale > 0f ? previousTimeScale : 1f;
        ModalUi.Close();
    }

    private void OnDisable() => Close();

    // LateUpdate: o menu de pausa já viu o Esc neste frame (e ignorou-o por haver um painel aberto)
    private void LateUpdate()
    {
        if (!IsOpen) return;

        // Trocaste de personagem (o ModuleController desliga-se) ou carregaste Esc
        if (controller == null || !controller.isActiveAndEnabled || Input.GetKeyDown(KeyCode.Escape))
        {
            Close();
            return;
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void OnChanged(IModuleInfo module) => Refresh();
    private void OnEnergyChanged(float current, float max) => Refresh();

    // ---------- Ações ----------

    private void Deposit(IModuleInfo module)
    {
        if (module == null) return;

        // Se não couber, volta ao chão em vez de se perder
        if (!storage.TryStore(module)) PlaceInWorld(module);
    }

    private void DepositMain(int index)
    {
        if (inventory.GetMain(index) == null || !TryPay()) return;
        Deposit(inventory.DropMain(index));
    }

    private void DepositExtra()
    {
        if (inventory.Extra == null || !TryPay()) return;
        Deposit(inventory.DropExtra());
    }

    // Cada operação gasta energia. Sem sistema de energia, ou com custo 0, é grátis.
    private bool TryPay()
    {
        if (supply == null || energyCost <= 0f) return true;
        if (supply.TrySpend(energyCost)) return true;

        supply.NotifyDenied();
        return false;
    }

    private void Withdraw(IModuleInfo module)
    {
        if (module is not ModulePickup pickup || !storage.Contains(module) || !TryPay()) return;
        storage.TryWithdraw(module);

        // Se os slots estiverem cheios há troca: o módulo antigo cai onde o novo estava, ou seja, na saída
        pickup.transform.SetPositionAndRotation(outputPosition, outputRotation);

        if (!controller.TryPickup(pickup)) storage.TryStore(module);
    }

    private void PlaceInWorld(IModuleInfo module)
    {
        if (module is ModulePickup pickup) pickup.DropAt(outputPosition, outputRotation);
    }

    // ---------- Apresentação ----------

    private void Refresh()
    {
        if (!IsOpen) return;

        if (titleText != null) titleText.text = string.Format(titleFormat, controller.name);
        if (weightText != null) weightText.text = string.Format(weightFormat, inventory.TotalMass);

        canPay = supply == null || energyCost <= 0f || supply.CanAfford(energyCost);
        if (energyText != null)
        {
            energyText.text = supply == null ? "" : string.Format(canPay ? energyFormat : noEnergyFormat, supply.Current, supply.Max, energyCost);
            energyText.color = canPay ? mutedColor : noEnergyColor;
        }

        ClearChildren(carryingList);
        for (int i = 0; i < ModuleInventory.MainSlotCount; i++)
        {
            int slot = i;
            AddCarryRow($"{mainSlotLabel} {i + 1}", inventory.GetMain(i), () => DepositMain(slot));
        }
        AddCarryRow(extraSlotLabel, inventory.Extra, DepositExtra);

        ClearChildren(storedList);
        if (storage.Count == 0) AddRow(storedList, emptyStorageText, mutedColor, null, null);
        foreach (IModuleInfo module in storage.Modules)
        {
            IModuleInfo captured = module;
            AddRow(storedList, $"{module.ModuleName}  ({module.Mass:0.##} kg)", normalColor, withdrawText, () => Withdraw(captured));
        }
    }

    private void AddCarryRow(string slotName, IModuleInfo module, UnityAction onDeposit)
    {
        if (module == null)
        {
            AddRow(carryingList, $"{slotName}:  {emptySlotText}", mutedColor, null, null);
            return;
        }

        AddRow(carryingList, $"{slotName}:  {module.ModuleName}  ({module.Mass:0.##} kg)", normalColor, depositText, onDeposit);
    }

    private void AddRow(RectTransform parent, string text, Color color, string buttonText, UnityAction onClick)
    {
        ModuleStationRow row = Instantiate(rowTemplate, parent);
        row.gameObject.SetActive(true);
        row.Setup(text, color, buttonText, onClick, canPay);
    }

    private void ClearChildren(RectTransform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            Transform child = parent.GetChild(i);
            if (rowTemplate != null && child == rowTemplate.transform) continue; // o molde não se apaga

            child.gameObject.SetActive(false); // sai do layout já; o Destroy só acontece no fim do frame
            Destroy(child.gameObject);
        }
    }

    // ---------- Preparar a UI ----------

    private void EnsureBuilt()
    {
        if (canvasRoot == null) BuildCanvas();

        if (carryingList == null || storedList == null)
            Debug.LogError($"{name}: faltam as listas (A levar / No armazém) na UI do painel.", this);

        if (rowTemplate == null)
        {
            // UI própria sem molde de linha: cria-se um por código
            rowTemplate = BuildRowTemplate((storedList != null ? storedList : (RectTransform)canvasRoot.transform));
            rowTemplate.gameObject.SetActive(false);
        }

        if (closeButton != null && !closeWired)
        {
            closeButton.onClick.AddListener(Close);
            closeWired = true;
        }

        EnsureEventSystem();
    }

    private static void EnsureEventSystem()
    {
        if (FindFirstObjectByType<EventSystem>() != null) return;

        GameObject go = new GameObject("EventSystem", typeof(EventSystem));
        UnityEngine.InputSystem.UI.InputSystemUIInputModule module = go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        module.AssignDefaultActions();
    }

    // Cria a UI por código e guarda as referências nos campos acima
    [ContextMenu("Gerar UI editável (depois edita à mão)")]
    private void GenerateEditableUi()
    {
        if (Application.isPlaying) return;
        if (canvasRoot != null)
        {
            Debug.LogWarning($"{name}: já há uma UI atribuída. Apaga-a e limpa os campos para gerar de novo.", this);
            return;
        }

        BuildCanvas();
        canvasRoot.SetActive(true); // visível para a poderes editar; em jogo começa escondida

#if UNITY_EDITOR
        UnityEditor.Undo.RegisterCreatedObjectUndo(canvasRoot, "Gerar UI da estação");
        UnityEditor.EditorUtility.SetDirty(this);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
    }

    private void BuildCanvas()
    {
        canvasRoot = new GameObject("StationCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasRoot.transform.SetParent(transform, false);

        Canvas canvas = canvasRoot.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = canvasRoot.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        // Fundo escuro que também apanha os cliques
        GameObject backdrop = new GameObject("Backdrop", typeof(RectTransform), typeof(Image));
        backdrop.transform.SetParent(canvasRoot.transform, false);
        backdrop.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f);
        Stretch(backdrop.GetComponent<RectTransform>());

        GameObject panel = new GameObject("Panel", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        panel.transform.SetParent(canvasRoot.transform, false);
        panel.GetComponent<Image>().color = new Color(0.10f, 0.12f, 0.15f, 0.97f);

        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = panelRect.anchorMax = panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(820f, 0f);

        VerticalLayoutGroup layout = panel.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(32, 32, 28, 28);
        layout.spacing = 12f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        panel.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        Color heading = new Color(0.55f, 0.8f, 1f);
        titleText = CreateText(panel.transform, "Estação de módulos", 36f, FontStyles.Bold, normalColor, TextAlignmentOptions.MidlineLeft);
        weightText = CreateText(panel.transform, "", 22f, FontStyles.Normal, mutedColor, TextAlignmentOptions.MidlineLeft);
        energyText = CreateText(panel.transform, "", 22f, FontStyles.Normal, mutedColor, TextAlignmentOptions.MidlineLeft);

        CreateText(panel.transform, "A levar", 26f, FontStyles.Bold, heading, TextAlignmentOptions.MidlineLeft);
        carryingList = CreateList(panel.transform, "CarryingList");

        CreateText(panel.transform, "No armazém", 26f, FontStyles.Bold, heading, TextAlignmentOptions.MidlineLeft);
        storedList = CreateList(panel.transform, "StoredList");

        CreateText(panel.transform, "E ou Esc para fechar", 18f, FontStyles.Italic, mutedColor, TextAlignmentOptions.MidlineLeft);
        closeButton = CreateButton(panel.transform, "Fechar", 200f, out _);

        // Molde de uma linha (desativado): é copiado para cada módulo
        rowTemplate = BuildRowTemplate(panel.transform);
        rowTemplate.gameObject.SetActive(false);
    }

    private ModuleStationRow BuildRowTemplate(Transform parent)
    {
        GameObject row = new GameObject("RowTemplate", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement), typeof(ModuleStationRow));
        row.transform.SetParent(parent, false);
        row.GetComponent<LayoutElement>().preferredHeight = 44f;

        HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
        layout.spacing = 12f;
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        TMP_Text label = CreateText(row.transform, "", 24f, FontStyles.Normal, normalColor, TextAlignmentOptions.MidlineLeft);
        label.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        Button button = CreateButton(row.transform, depositText, 170f, out TMP_Text buttonLabel);

        ModuleStationRow component = row.GetComponent<ModuleStationRow>();
        component.Bind(label, button, buttonLabel);
        return component;
    }

    private static RectTransform CreateList(Transform parent, string objectName)
    {
        GameObject list = new GameObject(objectName, typeof(RectTransform), typeof(VerticalLayoutGroup));
        list.transform.SetParent(parent, false);

        VerticalLayoutGroup layout = list.GetComponent<VerticalLayoutGroup>();
        layout.spacing = 6f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        return list.GetComponent<RectTransform>();
    }

    private static TMP_Text CreateText(Transform parent, string text, float size, FontStyles style, Color color, TextAlignmentOptions alignment)
    {
        GameObject go = new GameObject("Text", typeof(RectTransform));
        go.transform.SetParent(parent, false);

        TextMeshProUGUI label = go.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = size;
        label.fontStyle = style;
        label.color = color;
        label.alignment = alignment;
        label.raycastTarget = false;
        return label;
    }

    private static Button CreateButton(Transform parent, string text, float width, out TMP_Text label)
    {
        GameObject go = new GameObject("Button", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
        go.transform.SetParent(parent, false);

        Image image = go.GetComponent<Image>();
        image.color = new Color(0.20f, 0.45f, 0.65f, 1f);

        Button button = go.GetComponent<Button>();
        button.targetGraphic = image;

        LayoutElement size = go.GetComponent<LayoutElement>();
        size.minWidth = size.preferredWidth = width;
        size.minHeight = size.preferredHeight = 40f;

        label = CreateText(go.transform, text, 22f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
        Stretch(label.rectTransform);
        return button;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
