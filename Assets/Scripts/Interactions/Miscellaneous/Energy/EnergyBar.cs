using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Barra de energia no ecrã. Constrói-se sozinha em código (não precisa de prefab) e só lê a energia
/// (IEnergyReadout), por isso não sabe quem a gasta. Pisca a vermelho quando um gasto é recusado.
/// Pôr em qualquer objeto da cena (ex.: junto do EnergySupply).
/// </summary>
public class EnergyBar : MonoBehaviour
{
    [SerializeField] private EnergySupply supply;   // vazio = a primeira da cena
    [SerializeField] private Vector2 anchoredPosition = new Vector2(24f, -24f); // canto superior esquerdo
    [SerializeField] private Vector2 size = new Vector2(340f, 30f);
    [SerializeField][Range(0f, 1f)] private float lowThreshold = 0.25f;

    private static readonly Color Background = new Color(0f, 0f, 0f, 0.55f);
    private static readonly Color Full = new Color(0.30f, 0.85f, 0.45f, 1f);
    private static readonly Color Low = new Color(0.95f, 0.65f, 0.20f, 1f);
    private static readonly Color Flash = new Color(0.85f, 0.15f, 0.15f, 0.85f);

    private IEnergyReadout readout;
    private GameObject canvasRoot;
    private Image background;
    private Image fill;
    private RectTransform fillRect;
    private TMP_Text label;
    private float flashTimer;

    private void Awake() => Build();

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
        if (flashTimer <= 0f) return;

        flashTimer -= Time.unscaledDeltaTime;
        background.color = flashTimer > 0f ? Flash : Background;
    }

    private void OnChanged(float current, float max) => Refresh();
    private void OnDenied() => flashTimer = 0.4f;

    private void Refresh()
    {
        if (readout == null) return;

        float normalized = readout.Normalized;
        fill.enabled = normalized > 0.001f;
        fillRect.anchorMax = new Vector2(Mathf.Clamp01(normalized), 1f);
        fill.color = normalized <= lowThreshold ? Low : Full;
        label.text = readout.IsEmpty ? "SEM ENERGIA" : $"Energia  {readout.Current:0}/{readout.Max:0}";
    }

    private void Build()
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

        background = CreateImage(canvasRoot.transform, "Background", Background);
        RectTransform bg = background.rectTransform;
        bg.anchorMin = bg.anchorMax = bg.pivot = new Vector2(0f, 1f);
        bg.anchoredPosition = anchoredPosition;
        bg.sizeDelta = size;

        fill = CreateImage(background.transform, "Fill", Full);
        fillRect = fill.rectTransform;
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = new Vector2(3f, 3f);
        fillRect.offsetMax = new Vector2(-3f, -3f);

        GameObject text = new GameObject("Label", typeof(RectTransform));
        text.transform.SetParent(background.transform, false);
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

        canvasRoot.SetActive(false);
    }

    private static Image CreateImage(Transform parent, string name, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);

        Image image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }
}
