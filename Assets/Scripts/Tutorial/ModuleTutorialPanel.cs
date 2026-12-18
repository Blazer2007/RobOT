using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// O painel do tutorial no ecrã (só apresentação: implementa ITutorialView).
/// A INTERFACE PODE SER TUA: arrasta para "Instruction" o texto que leva a instrução (e, se quiseres, o
/// título, o rodapé, a barra e o objeto a ligar/desligar). Se "Instruction" estiver vazio, o painel é
/// criado por código. Para partir de um já feito e editá-lo à mão: menu de contexto do componente
/// (os três pontinhos) -> "Gerar UI editável".
/// </summary>
public class ModuleTutorialPanel : MonoBehaviour, ITutorialView
{
    [Header("UI (opcional): vazio = criada por código")]
    [SerializeField] private GameObject canvasRoot;       // o que se liga e desliga
    [SerializeField] private TMP_Text titleLabel;         // opcional: "Escudo (1/3)"
    [SerializeField] private TMP_Text instruction;
    [SerializeField] private TMP_Text hintLabel;          // opcional: "Enter - saltar | H - rever"
    [SerializeField] private Image holdFill;              // opcional: barra dos passos de manter

    [Header("Texto")]
    [SerializeField] private string titleFormat = "{0}  ({1}/{2})"; // {0} módulo, {1} passo, {2} total
    [SerializeField] private string hint = "Enter - saltar    H - rever";

    [Header("Só para a UI criada por código")]
    [SerializeField] private Color backgroundColor = new Color(0f, 0f, 0f, 0.65f);
    [SerializeField] private Color barColor = new Color(0.30f, 0.85f, 0.45f, 1f);
    [SerializeField] private Vector2 anchoredPosition = new Vector2(0f, 130f); // acima do centro-fundo
    [SerializeField] private Vector2 size = new Vector2(720f, 130f);

    private void Awake()
    {
        if (instruction == null) BuildCanvas();
        if (canvasRoot == null) canvasRoot = instruction.canvas != null ? instruction.canvas.gameObject : instruction.gameObject;
        canvasRoot.SetActive(false);
    }

    private bool shown; // o que os tutoriais pediram; a pausa só esconde por cima disto

    // com o jogo em pausa (timeScale 0) a caixa some e volta sozinha ao retomar
    private void Update() => canvasRoot.SetActive(shown && Time.timeScale > 0f);

    public void Show(string title, string text, int stepIndex, int stepCount)
    {
        shown = true;
        canvasRoot.SetActive(Time.timeScale > 0f);
        if (titleLabel != null) titleLabel.text = string.Format(titleFormat, title, stepIndex + 1, stepCount);
        instruction.text = text;
        if (hintLabel != null) hintLabel.text = hint;
        SetHoldProgress(0f);
    }

    public void SetHoldProgress(float normalized)
    {
        if (holdFill == null) return;

        holdFill.enabled = normalized > 0.001f;
        if (holdFill.type == Image.Type.Filled) holdFill.fillAmount = normalized;
        else holdFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(normalized), holdFill.rectTransform.anchorMax.y);
    }

    public void Hide()
    {
        shown = false;
        if (canvasRoot != null) canvasRoot.SetActive(false);
    }

    [ContextMenu("Gerar UI editável (depois edita à mão)")]
    private void GenerateEditableUi()
    {
        if (Application.isPlaying) return;
        if (instruction != null)
        {
            Debug.LogWarning($"{name}: já há uma UI atribuída. Apaga-a e limpa os campos para gerar de novo.", this);
            return;
        }

        BuildCanvas();
        canvasRoot.SetActive(true);

#if UNITY_EDITOR
        UnityEditor.Undo.RegisterCreatedObjectUndo(canvasRoot, "Gerar UI do tutorial");
        UnityEditor.EditorUtility.SetDirty(this);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
    }

    private void BuildCanvas()
    {
        canvasRoot = new GameObject("TutorialCanvas", typeof(Canvas), typeof(CanvasScaler));
        canvasRoot.transform.SetParent(transform, false);

        Canvas canvas = canvasRoot.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30; // acima da barra de energia (20), abaixo da estação (100)

        CanvasScaler scaler = canvasRoot.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        Image background = CreateImage(canvasRoot.transform, "Background", backgroundColor);
        RectTransform bg = background.rectTransform;
        bg.anchorMin = bg.anchorMax = bg.pivot = new Vector2(0.5f, 0f);
        bg.anchoredPosition = anchoredPosition;
        bg.sizeDelta = size;

        titleLabel = CreateText(background.transform, "Title", 22f, FontStyles.Bold, new Vector2(0f, 0.68f), Vector2.one);
        instruction = CreateText(background.transform, "Instruction", 30f, FontStyles.Normal, new Vector2(0f, 0.28f), new Vector2(1f, 0.68f));
        hintLabel = CreateText(background.transform, "Hint", 16f, FontStyles.Italic, new Vector2(0f, 0.05f), new Vector2(1f, 0.28f));
        hintLabel.color = new Color(1f, 1f, 1f, 0.6f);

        holdFill = CreateImage(background.transform, "HoldFill", barColor);
        RectTransform fr = holdFill.rectTransform;
        fr.anchorMin = Vector2.zero;
        fr.anchorMax = new Vector2(0f, 0.04f);
        fr.offsetMin = fr.offsetMax = Vector2.zero;
        holdFill.enabled = false;
    }

    private static TMP_Text CreateText(Transform parent, string objectName, float fontSize, FontStyles style, Vector2 anchorMin, Vector2 anchorMax)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform));
        go.transform.SetParent(parent, false);

        TMP_Text text = go.AddComponent<TextMeshProUGUI>();
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.raycastTarget = false;

        RectTransform rect = text.rectTransform;
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = new Vector2(12f, 0f);
        rect.offsetMax = new Vector2(-12f, 0f);
        return text;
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
