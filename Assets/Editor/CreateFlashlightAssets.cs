using UnityEditor;
using UnityEngine;

// Ferramenta TEMPORÁRIA de editor: cria os assets placeholder da lanterna de uma vez.
// Menu: RobOT > Criar assets da Lanterna
//  - ScriptableObjects/Modules/Flashlight.asset  (ModuleData: slot principal, clique, alcance 12 m)
//  - Prefabs/FlashlightAbility.prefab            (Flashlight + Spot Light; o ModuleController instancia-o)
//  - Prefabs/FlashlightPickup.prefab             (a lanterna no chão: cilindro amarelo provisório)
//  - Prefabs/LightSensor.prefab                  (painel que ativa com luz: liga-se a portas, plataformas...)
//  - Prefabs/LightPlatform.prefab                (plataforma que só existe enquanto iluminada)
// Assets que já existam não são substituídos. Depois de correr, podes apagar este script.
public static class CreateFlashlightAssets
{
    private const string DataPath = "Assets/ScriptableObjects/Modules/Flashlight.asset";
    private const string AbilityPath = "Assets/Prefabs/FlashlightAbility.prefab";
    private const string PickupPath = "Assets/Prefabs/FlashlightPickup.prefab";
    private const string SensorPath = "Assets/Prefabs/LightSensor.prefab";
    private const string PlatformPath = "Assets/Prefabs/LightPlatform.prefab";
    private const string MaterialPath = "Assets/Materials/Placeholder_Flashlight.mat";

    [MenuItem("RobOT/Criar assets da Lanterna")]
    public static void Create()
    {
        GameObject ability = AssetDatabase.LoadAssetAtPath<GameObject>(AbilityPath) ?? CreateAbility();
        ModuleData data = AssetDatabase.LoadAssetAtPath<ModuleData>(DataPath) ?? CreateData(ability);
        Material yellow = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath) ?? CreateMaterial();

        if (AssetDatabase.LoadAssetAtPath<GameObject>(PickupPath) == null) CreatePickup(data, yellow);
        if (AssetDatabase.LoadAssetAtPath<GameObject>(SensorPath) == null) CreateSensor(yellow);
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PlatformPath) == null) CreatePlatform();

        AssetDatabase.SaveAssets();
        Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(PickupPath);
        EditorGUIUtility.PingObject(Selection.activeObject);
        Debug.Log("CreateFlashlightAssets: lanterna, sensor e plataforma de luz prontos em Assets/Prefabs.");
    }

    private static GameObject CreateAbility()
    {
        var root = new GameObject("FlashlightAbility");
        var flashlight = root.AddComponent<Flashlight>();

        var beamGo = new GameObject("Beam");
        beamGo.transform.SetParent(root.transform, false);
        var beam = beamGo.AddComponent<Light>();
        beam.type = LightType.Spot;
        beam.spotAngle = 35f;
        beam.innerSpotAngle = 20f;
        beam.intensity = 30f;
        beam.range = 12f;
        beam.color = new Color(1f, 0.95f, 0.8f);
        beam.shadows = LightShadows.Soft;

        var so = new SerializedObject(flashlight);
        so.FindProperty("beam").objectReferenceValue = beam;
        so.ApplyModifiedPropertiesWithoutUndo();

        return Save(root, AbilityPath);
    }

    private static ModuleData CreateData(GameObject ability)
    {
        var data = ScriptableObject.CreateInstance<ModuleData>();
        AssetDatabase.CreateAsset(data, DataPath);

        // Campos [field: SerializeField] com private set: muda-se pelo SerializedObject
        var so = new SerializedObject(data);
        so.FindProperty("<ModuleName>k__BackingField").stringValue = "Lanterna";
        so.FindProperty("<SlotType>k__BackingField").enumValueIndex = (int)ModuleSlotType.Main;
        so.FindProperty("<Activation>k__BackingField").enumValueIndex = (int)ModuleActivation.Click;
        so.FindProperty("<Range>k__BackingField").floatValue = 12f;   // alcance da luz (m)
        so.FindProperty("<Cooldown>k__BackingField").floatValue = 0.2f;
        so.FindProperty("<AbilityPrefab>k__BackingField").objectReferenceValue = ability;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(data);
        return data;
    }

    private static Material CreateMaterial()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var mat = new Material(shader) { color = new Color(1f, 0.8f, 0.1f) };
        AssetDatabase.CreateAsset(mat, MaterialPath);
        return mat;
    }

    private static void CreatePickup(ModuleData data, Material material)
    {
        // Collider no mesmo objeto do ModulePickup (o PlayerInteractor procura aí)
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = "FlashlightPickup";
        go.transform.localScale = new Vector3(0.15f, 0.2f, 0.15f);
        go.transform.rotation = Quaternion.Euler(90f, 0f, 0f); // deitada
        go.GetComponent<Renderer>().sharedMaterial = material;
        go.AddComponent<Rigidbody>();
        var pickup = go.AddComponent<ModulePickup>();
        var so = new SerializedObject(pickup);
        so.FindProperty("data").objectReferenceValue = data;
        so.ApplyModifiedPropertiesWithoutUndo();
        Save(go, PickupPath);
    }

    private static void CreateSensor(Material material)
    {
        // Painel na parede: ilumina-o com a lanterna e fica ativo
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "LightSensor";
        go.transform.localScale = new Vector3(0.6f, 0.6f, 0.1f);
        go.GetComponent<Renderer>().sharedMaterial = material;
        go.AddComponent<LightSensor>();
        go.AddComponent<ActivationRequirement>(); // pronto a arrastar para os requisitos de uma porta
        Save(go, SensorPath);
    }

    private static void CreatePlatform()
    {
        // Parte sólida (some no escuro) + trigger um pouco maior (é o que o sensor "vê", mesmo escondida)
        var root = GameObject.CreatePrimitive(PrimitiveType.Cube);
        root.name = "LightPlatform";
        root.transform.localScale = new Vector3(2f, 0.2f, 2f);

        var area = new GameObject("LightArea");
        area.transform.SetParent(root.transform, false);
        var trigger = area.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = new Vector3(1.1f, 3f, 1.1f);

        root.AddComponent<LightSensor>();
        root.AddComponent<RevealWhenLit>();
        Save(root, PlatformPath);
    }

    private static GameObject Save(GameObject temp, string path)
    {
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(temp, path);
        Object.DestroyImmediate(temp);
        return prefab;
    }
}
