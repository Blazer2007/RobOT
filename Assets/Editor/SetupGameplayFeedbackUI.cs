using TMPro;
using UnityEditor;
using UnityEngine;

// Ferramenta TEMPORÁRIA de editor: acrescenta a UI de feedback ao Canvas.prefab (GrayMap e TestingGrounds usam-no).
// Menu: RobOT > UI: montar feedback de jogo
//  - CharacterStatus (canto inferior esquerdo): quem controlas + estado do O.T
//  - GameMessage (em cima, ao centro): mensagens curtas ("Checkpoint", "Uma porta abriu"...)
//  - GameFeedbackHooks + InteractHighlighter no objeto Canvas
//  - cria Assets/Materials/InteractHighlight.mat
// Pode correr-se outra vez: não duplica. Depois de usar, podem apagar este script.
public static class SetupGameplayFeedbackUI
{
    private const string CanvasPath = "Assets/Prefabs/General/Canvas.prefab";
    private const string MaterialPath = "Assets/Materials/InteractHighlight.mat";

    [MenuItem("RobOT/UI: montar feedback de jogo")]
    public static void Setup()
    {
        Shader shader = Shader.Find("RobOT/InteractHighlight");
        if (shader == null)
        {
            EditorUtility.DisplayDialog("UI", "Não encontrei o shader RobOT/InteractHighlight (Assets/Shaders/InteractHighlight.shader).", "OK");
            return;
        }
        var mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (mat == null)
        {
            mat = new Material(shader) { name = "InteractHighlight" };
            AssetDatabase.CreateAsset(mat, MaterialPath);
        }

        GameObject root = PrefabUtility.LoadPrefabContents(CanvasPath);
        try
        {
            RectTransform canvas = root.GetComponent<RectTransform>();
            var existing = root.GetComponent<InteractionMessageUI>();
            TMP_Text fontSource = existing != null ? new SerializedObject(existing).FindProperty("label").objectReferenceValue as TMP_Text : null;
            Transform pause = root.transform.Find("PausePanel");

            // ---- Painel da personagem ----
            if (root.transform.Find("CharacterStatus") == null)
            {
                RectTransform panel = NewRect("CharacterStatus", canvas, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f));
                panel.anchoredPosition = new Vector2(24f, 24f);
                panel.sizeDelta = new Vector2(260f, 56f);
                TMP_Text ot = NewText("OT", panel, 18, TextAlignmentOptions.BottomLeft);
                Place(ot.rectTransform, 0f, 0.5f);
                TMP_Text rob = NewText("Rob", panel, 18, TextAlignmentOptions.BottomLeft);
                Place(rob.rectTransform, 0.5f, 1f);
                CopyFont(fontSource, rob);
                CopyFont(fontSource, ot);
                var ui = panel.gameObject.AddComponent<CharacterStatusUI>();
                SetRef(ui, "robLabel", rob);
                SetRef(ui, "otLabel", ot);
                BeforePause(panel, pause);
            }

            // ---- Mensagens curtas ----
            if (root.transform.Find("GameMessage") == null)
            {
                RectTransform msg = NewRect("GameMessage", canvas, new Vector2(0.5f, 0.75f), new Vector2(0.5f, 0.75f), new Vector2(0.5f, 0.5f));
                msg.sizeDelta = new Vector2(600f, 40f);
                TMP_Text label = msg.gameObject.AddComponent<TextMeshProUGUI>();
                label.fontSize = 22;
                label.alignment = TextAlignmentOptions.Center;
                label.raycastTarget = false;
                label.text = "";
                CopyFont(fontSource, label);
                msg.gameObject.AddComponent<CanvasGroup>();
                var feed = msg.gameObject.AddComponent<GameMessageFeed>();
                SetRef(feed, "label", label);
                BeforePause(msg, pause);
            }

            // ---- Ligações e realce ----
            if (root.GetComponent<GameFeedbackHooks>() == null) root.AddComponent<GameFeedbackHooks>();
            var highlighter = root.GetComponent<InteractHighlighter>();
            if (highlighter == null) highlighter = root.AddComponent<InteractHighlighter>(); // "??" não serve com objetos do Unity
            SetRef(highlighter, "highlight", mat);

            // A cor normal do texto de interação fica a que o texto já tinha
            var message = root.GetComponent<InteractionMessageUI>();
            if (message != null)
            {
                var so = new SerializedObject(message);
                var label = so.FindProperty("label").objectReferenceValue as TMP_Text;
                if (label != null) so.FindProperty("normalColor").colorValue = label.color;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            PrefabUtility.SaveAsPrefabAsset(root, CanvasPath, out bool saved);
            if (!saved)
            {
                EditorUtility.DisplayDialog("UI", "Não consegui gravar o Canvas.prefab.", "OK");
                return;
            }
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("SetupGameplayFeedbackUI: UI de feedback montada no Canvas.prefab.");
    }

    private static RectTransform NewRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        return rt;
    }

    private static TMP_Text NewText(string name, Transform parent, float size, TextAlignmentOptions align)
    {
        RectTransform rt = NewRect(name, parent, Vector2.zero, Vector2.one, new Vector2(0f, 0f));
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.fontSize = size;
        t.alignment = align;
        t.raycastTarget = false;
        return t;
    }

    private static void CopyFont(TMP_Text from, TMP_Text to)
    {
        if (from == null || to == null) return;
        to.font = from.font;
        to.fontSharedMaterial = from.fontSharedMaterial;
    }

    // Ocupa uma faixa vertical do pai (0..1)
    private static void Place(RectTransform rt, float yMin, float yMax)
    {
        rt.anchorMin = new Vector2(0f, yMin);
        rt.anchorMax = new Vector2(1f, yMax);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    // Fica por baixo do menu de pausa
    private static void BeforePause(Transform t, Transform pause)
    {
        if (pause != null) t.SetSiblingIndex(pause.GetSiblingIndex());
    }

    private static void SetRef(Object target, string field, Object value)
    {
        var so = new SerializedObject(target);
        so.FindProperty(field).objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
