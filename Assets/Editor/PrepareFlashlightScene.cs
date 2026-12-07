using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Ferramenta TEMPORÁRIA de editor: transforma a cópia da GrayMap numa cena de teste da lanterna.
// Menu: RobOT > Preparar cena da lanterna (com a cópia da GrayMap ABERTA)
//  - apaga todos os níveis (fica só o "GeneralObjects": Rob, O.T, câmara, Canvas, managers...)
//  - cria "Level3(Flashlight)" com um chão, para montares a fase lá dentro
//  - põe o Rob e o O.T em cima do chão, com um Terminal para ligar o O.T
//  - cria um CheckpointManager e limpa as salas antigas do RoomManager
//  - baixa a luz da cena e põe a lanterna (placeholder) no chão
// Não guarda a cena: confirma o resultado e faz Ctrl+S. Depois de usar, podes apagar este script.
public static class PrepareFlashlightScene
{
    private const string KeepRoot = "GeneralObjects";
    private const string LevelName = "Level3(Flashlight)";
    private const string TerminalPath = "Assets/Prefabs/Terminal.prefab";
    private const string PickupPath = "Assets/Prefabs/FlashlightPickup.prefab";

    [MenuItem("RobOT/Preparar cena da lanterna")]
    public static void Prepare()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name == "GrayMap")
        {
            EditorUtility.DisplayDialog("Cena da lanterna", "Esta é a GrayMap original! Abre a CÓPIA.", "OK");
            return;
        }

        GameObject general = GameObject.Find(KeepRoot);
        if (general == null)
        {
            EditorUtility.DisplayDialog("Cena da lanterna", $"Não encontrei o '{KeepRoot}'. Abre a cópia da GrayMap.", "OK");
            return;
        }

        if (!EditorUtility.DisplayDialog("Cena da lanterna",
                $"Vou apagar todos os objetos de topo da cena '{scene.name}' menos o '{KeepRoot}' e montar a cena de teste. Continuar?",
                "Sim", "Cancelar"))
            return;

        Undo.SetCurrentGroupName("Preparar cena da lanterna");
        int undoGroup = Undo.GetCurrentGroup();

        // 1. Apagar os níveis
        foreach (GameObject root in scene.GetRootGameObjects())
            if (root != general) Undo.DestroyObjectImmediate(root);

        // 2. Nível novo com chão
        var level = new GameObject(LevelName);
        Undo.RegisterCreatedObjectUndo(level, "Nível");
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Undo.RegisterCreatedObjectUndo(floor, "Chão");
        floor.name = "Floor";
        floor.transform.SetParent(level.transform, false);
        floor.transform.localPosition = new Vector3(0f, -0.5f, 0f);
        floor.transform.localScale = new Vector3(30f, 1f, 30f);
        int ground = LayerMask.NameToLayer("Ground");
        if (ground >= 0) floor.layer = ground;

        // 3. Personagens em cima do chão
        ResettableTransform rob = FindCharacter(general, "Rob");
        ResettableTransform ot = FindCharacter(general, "OT");
        Place(rob, new Vector3(0f, 1f, 0f));
        Place(ot, new Vector3(2f, 1f, 0f));

        // 4. Terminal para ligar o O.T (o antigo estava num nível apagado)
        var terminalPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TerminalPath);
        if (terminalPrefab != null && ot != null)
        {
            var terminalGo = (GameObject)PrefabUtility.InstantiatePrefab(terminalPrefab, level.transform);
            Undo.RegisterCreatedObjectUndo(terminalGo, "Terminal");
            terminalGo.transform.position = new Vector3(2f, 0f, 2f);
            var terminal = terminalGo.GetComponentInChildren<Terminal>();
            SetReference(ot.GetComponent<RobotPowerUp>(), "sourceBehaviour", terminal);
            SetReference(ot.GetComponent<FollowInput>(), "sourceBehaviour", terminal);
        }

        // 5. CheckpointManager (o antigo estava num nível apagado)
        if (Object.FindFirstObjectByType<CheckpointManager>() == null)
        {
            var managerGo = new GameObject("CheckpointManager");
            Undo.RegisterCreatedObjectUndo(managerGo, "CheckpointManager");
            managerGo.transform.SetParent(general.transform, false);
            var manager = managerGo.AddComponent<CheckpointManager>();
            SetReference(manager, "rob", rob);
            SetReference(manager, "ot", ot);
        }

        // 6. RoomManager: as salas antigas já não existem
        var roomManager = general.GetComponentInChildren<RoomManager>(true);
        if (roomManager != null)
        {
            var so = new SerializedObject(roomManager);
            so.FindProperty("rooms").ClearArray();
            so.FindProperty("currentRoom").objectReferenceValue = null;
            so.ApplyModifiedProperties();
        }

        // 7. Escurecer a cena para a lanterna se notar
        foreach (Light light in general.GetComponentsInChildren<Light>(true))
        {
            if (light.type != LightType.Directional) continue;
            Undo.RecordObject(light, "Luz");
            light.intensity = 0.1f;
        }
        RenderSettings.ambientIntensity = 0.2f; // (isto não entra no Ctrl+Z)
        RenderSettings.reflectionIntensity = 0.2f;

        // 8. A lanterna no chão, ao lado do Rob
        var pickupPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PickupPath);
        if (pickupPrefab != null)
        {
            var pickup = (GameObject)PrefabUtility.InstantiatePrefab(pickupPrefab, level.transform);
            Undo.RegisterCreatedObjectUndo(pickup, "Lanterna");
            pickup.transform.position = new Vector3(0f, 0.3f, 2f);
        }
        else Debug.LogWarning("PrepareFlashlightScene: corre primeiro 'RobOT > Criar assets da Lanterna' para pôr a lanterna no chão.");

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = level;
        Debug.Log($"PrepareFlashlightScene: cena pronta. Monta a fase dentro de '{LevelName}' e guarda (Ctrl+S).", level);
    }

    private static ResettableTransform FindCharacter(GameObject general, string name)
    {
        foreach (ResettableTransform t in general.GetComponentsInChildren<ResettableTransform>(true))
            if (t.name == name && t.GetComponent<ControllableCharacter>() != null) return t;
        Debug.LogWarning($"PrepareFlashlightScene: não encontrei a personagem '{name}' no {KeepRoot}.");
        return null;
    }

    private static void Place(ResettableTransform character, Vector3 position)
    {
        if (character == null) return;
        Undo.RecordObject(character.transform, "Mover personagem");
        character.transform.position = position;
    }

    private static void SetReference(Object target, string field, Object value)
    {
        if (target == null) return;
        var so = new SerializedObject(target);
        SerializedProperty property = so.FindProperty(field);
        if (property == null) return;
        property.objectReferenceValue = value;
        so.ApplyModifiedProperties();
    }
}
