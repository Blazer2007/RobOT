using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Barra de energia no ecrã. Só lê a energia (IEnergyReadout), por isso não sabe quem a gasta.
/// Pisca quando um gasto é recusado.
///
/// A INTERFACE PODE SER TUA: arrasta para "Fill" a imagem que enche (e, se quiseres, o fundo, o texto
/// e o objeto a ligar/desligar). Se "Fill" estiver vazio, a barra é criada por código. Para partir de uma
/// barra já feita e editá-la à mão: menu de contexto do componente (os três pontinhos) -> "Gerar UI editável".
/// "Fill" pode ser uma Image do tipo Filled (Horizontal, precisa de um sprite) ou uma Image normal
/// esticada (a largura é ajustada pelos âncoras).
/// </summary>
public class EnergyBar : MonoBehaviour
{
    [SerializeField] private EnergySupply supply;   // vazio = a primeira da cena

    [Header("UI (opcional): vazio = criada por código")]
    [SerializeField] private GameObject canvasRoot; // o que se liga e desliga com a barra
    [SerializeField] private Image fill;
    [SerializeField] private Image backgroundImage; // opcional: pisca quando um gasto é recusado
    [SerializeField] private TMP_Text label;        // opcional

    [Header("Aspeto (valem também para a UI tua)")]
    [SerializeField] private Color fullColor = new Color(0.30f, 0.85f, 0.45f, 1f);
    [SerializeField] private Color lowColor = new Color(0.95f, 0.65f, 0.20f, 1f);
    [SerializeField][Range(0f, 1f)] private float lowThreshold = 0.25f;
    [SerializeField] private Color backgroundColor = new Color(0f, 0f, 0f, 0.55f);
    [SerializeField] private Color flashColor = new Color(0.85f, 0.15f, 0.15f, 0.85f);

    [Header("Texto")]
    [SerializeField] private string labelFormat = "Energia  {0:0}/{1:0}"; // {0} = atual, {1} = máxima
    [SerializeField] private string emptyText = "SEM ENERGIA";

    [Header("Só para a UI criada por código")]
    [SerializeField] private Vector2 anchoredPosition = new Vector2(24f, -24f); // canto superior esquerdo
    [SerializeField] private Vector2 size = new Vector2(340f, 30f);

    private IEnergyReadout readout;
    private float flashTimer;

    private void Awake()
    {
        if (fill == null) BuildCanvas();
        if (canvasRoot == null) canvasRoot = fill.canvas != null ? fill.canvas.gameObject : fill.gameObject;
    }

    private void OnEnable()
    {
        if (supply == null) supply = FindFirstObjectByType<EnergySupply>();
        if (supply == null) return;

        readout = supply.Pool;
        readout.Changed += OnChanged;
        readout.Denied += OnDenied;
        canvasRoot.SetActive(true);
        Refresh();
    }

    private void OnDisable()
    {
        if (readout != null)
        {
            readout.Changed -= OnChanged;
            readout.Denied -= OnDenied;
            readout = null;
        }
        if (canvasRoot != null) canvasRoot.SetActive(false);
    }

    private void Update()
    {
        if (flashTimer <= 0f || backgroundImage == null) return;

        flashTimer -= Time.unscaledDeltaTime;
        backgroundImage.color = flashTimer > 0f ? flashColor : backgroundColor;
    }

    private void OnChanged(float current, float max) => Refresh();
    private void OnDenied() => flashTimer = 0.4f;

    private void Refresh()
    {
        if (readout == null) return;

        float normalized = Mathf.Clamp01(readout.Normalized);
        fill.enabled = normalized > 0.001f;
        fill.color = normalized <= lowThreshold ? lowColor : fullColor;

        if (fill.type == Image.Type.Filled) fill.fillAmount = normalized;
        else fill.rectTransform.anchorMax = new Vector2(normalized, fill.rectTransform.anchorMax.y);

        if (label != null) label.text = readout.IsEmpty ? emptyText : string.Format(labelFormat, readout.Current, readout.Max);
    }

    // Cria a barra por código e guarda as referências nos campos acima
    [ContextMenu("Gerar UI editável (depois edita à mão)")]
    private void GenerateEditableUi()
    {
        if (Application.isPlaying) return;
        if (fill != null)
        {
            Debug.LogWarning($"{name}: já há uma UI atribuída. Apaga-a e limpa os campos para gerar de novo.", this);
            return;
        }

        BuildCanvas();
        canvasRoot.SetActive(true);

#if UNITY_EDITOR
        UnityEditor.Undo.RegisterCreatedObjectUndo(canvasRoot, "Gerar UI da energia");
        UnityEditor.EditorUtility.SetDirty(this);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
    }

    private void BuildCanvas()
    {
        canvasRoot = new GameObject("EnergyCanvas", typeof(Canvas), typeof(CanvasScaler));
        canvasRoot.transform.SetParent(transform, false);

        Canvas canvas = canvasRoot.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20; // abaixo do painel da estação (100)

        CanvasScaler scaler = canvasRoot.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        backgroundImage = CreateImage(canvasRoot.transform, "Background", backgroundColor);
        RectTransform bg = backgroundImage.rectTransform;
        bg.anchorMin = bg.anchorMax = bg.pivot = new Vector2(0f, 1f);
        bg.anchoredPosition = anchoredPosition;
        bg.sizeDelta = size;

        fill = CreateImage(backgroundImage.transform, "Fill", fullColor);
        RectTransform fr = fill.rectTransform;
        fr.anchorMin = Vector2.zero;
        fr.anchorMax = Vector2.one;
        fr.offsetMin = new Vector2(3f, 3f);
        fr.offsetMax = new Vector2(-3f, -3f);

        GameObject text = new GameObject("Label", typeof(RectTransform));
        text.transform.SetParent(backgroundImage.transform, false);
        label = text.AddComponent<TextMeshProUGUI>();
        label.fontSize = 18f;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Center;
        label.color = Color.white;
        label.raycastTarget = false;
        RectTransform lr = label.rectTransform;
        lr.anchorMin = Vector2.zero;
        lr.anchorMax = Vector2.one;
        lr.offsetMin = lr.offsetMax = Vector2.zero;
    }

    private static Image CreateImage(Transform parent, string objectName, Color color)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);

        Image image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }
}