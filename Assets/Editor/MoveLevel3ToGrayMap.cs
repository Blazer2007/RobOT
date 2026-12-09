using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.ProBuilder;
using UnityEngine.SceneManagement;

// Ferramenta TEMPORÁRIA de editor: passa o Nível 3 (Level3_Blackout) para a GrayMap.
// Menu: RobOT > Mover Nível 3 para a GrayMap
//  - o elevador de SAÍDA do Nível 2 passa a descer direto para a sala de entrada do Nível 3
//    (o elevador de teste do Nível 3 é apagado; a música dele passa para o do Nível 2)
//  - recorta uma porta à medida na parede do poço do Nível 2 e tira a parte da sala do Nível 3 que
//    ficava dentro do poço (sem paredes duplas)
//  - liga tudo às personagens da GrayMap (lanterna e bateria só para o Rob, O.T, som de bateria fraca...)
//  - pode correr-se outra vez: substitui o Nível 3 que já lá estiver
// A Level3_Blackout NÃO é alterada. Depois de usar, podem apagar este script.
public static class MoveLevel3ToGrayMap
{
    private const string GrayMap = "Assets/Scenes/GrayMap.unity";
    private const string Level3Scene = "Assets/Scenes/Level3_Blackout.unity";
    private const string Level2Name = "Level2(VentilationTower)";
    private const string Level3Name = "Level3(Blackout)";
    private const string L2ExitElevatorPrefix = "Elevator_Exit";

    // Nível 3 (espaço local): o poço do elevador de teste ocupa x -1..5, z 0..6; a sala de entrada começa em x = 5
    private static readonly Bounds L3ShaftBox = FromMinMax(new Vector3(-1.5f, -0.5f, -0.5f), new Vector3(5f, 5.5f, 6.5f));
    // Nível 2 (espaço local): parede do poço do elevador de saída em x = 61; a cabine pára em baixo em y = -42
    private static readonly Bounds L2DoorBox = FromMinMax(new Vector3(60.7f, -42f, -1.24f), new Vector3(61.3f, -42f + 3.65f, 1.24f));
    // Nível 3 -> Nível 2: x' = 66 - x, y' = y - 42, z' = 3 - z (rodado 180°)
    private static readonly Vector3 L3OriginInL2 = new Vector3(66f, -42f, 3f);

    [MenuItem("RobOT/Mover Nível 3 para a GrayMap")]
    public static void Move()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        Scene gray = EditorSceneManager.OpenScene(GrayMap, OpenSceneMode.Single);
        Scene source = EditorSceneManager.OpenScene(Level3Scene, OpenSceneMode.Additive);

        GameObject level2 = FindRoot(gray, Level2Name);
        GameObject l3 = FindRoot(source, Level3Name);
        GameObject general = FindRoot(gray, "GeneralObjects");
        if (level2 == null || l3 == null || general == null)
        {
            EditorUtility.DisplayDialog("Nível 3", $"Não encontrei '{Level2Name}', '{Level3Name}' ou 'GeneralObjects'.", "OK");
            EditorSceneManager.CloseScene(source, true);
            return;
        }

        Transform l2Exit = FindChildStartingWith(level2.transform, L2ExitElevatorPrefix);
        if (l2Exit == null)
        {
            EditorUtility.DisplayDialog("Nível 3", "Não encontrei o elevador de saída do Nível 2.", "OK");
            EditorSceneManager.CloseScene(source, true);
            return;
        }
        Vector3 exitLocal = level2.transform.InverseTransformPoint(l2Exit.position);
        if ((exitLocal - new Vector3(63.5f, -30f, 0f)).sqrMagnitude > 0.05f)
            Debug.LogWarning($"MoveLevel3ToGrayMap: o elevador de saída do Nível 2 está em {exitLocal} (esperava 63.5, -30, 0). " +
                             "Se o mudaram de sítio, o Nível 3 pode ficar desalinhado.");

        // Já havia um Nível 3 na GrayMap? Substitui.
        GameObject old = FindRoot(gray, Level3Name);
        if (old != null) Object.DestroyImmediate(old);

        // ---- Nível 3: tirar o elevador de teste e o poço de teste ----
        Transform arrival = FindChildStartingWith(l3.transform, "Elevator_Arrival");
        Transform music = arrival != null ? FindChildStartingWith(arrival, "ElevatorMusic") : null;
        Transform thruster = FindChildStartingWith(l3.transform, "Thruster");
        if (thruster != null) Object.DestroyImmediate(thruster.gameObject); // o O.T já traz o propulsor do Nível 2
        CutGeometry(l3.transform, "Level3_Walls", L3ShaftBox);
        AddExitShaft(l3.transform);

        // ---- Mover e alinhar ----
        SceneManager.MoveGameObjectToScene(l3, gray);
        l3.transform.SetPositionAndRotation(
            level2.transform.TransformPoint(L3OriginInL2),
            level2.transform.rotation * Quaternion.Euler(0f, 180f, 0f));

        // ---- Porta no poço do Nível 2 ----
        CutGeometry(level2.transform, "Level2_Walls", L2DoorBox);

        // ---- Elevador do Nível 2: música e energia do Nível 3 ----
        if (music != null) music.SetParent(l2Exit, true);
        if (arrival != null) Object.DestroyImmediate(arrival.gameObject);

        var power = l3.GetComponentInChildren<LabPower>(true);
        var powerReq = power != null ? power.GetComponent<ActivationRequirement>() : null;
        var mover = l2Exit.GetComponentInChildren<ElevatorMover>(true);
        var button = l2Exit.GetComponentInChildren<ElevatorButton>(true);
        if (mover != null && powerReq != null)
        {
            var so = new SerializedObject(mover);
            SerializedProperty req = so.FindProperty("travelRequirementBehaviour");
            if (req.objectReferenceValue != null && req.objectReferenceValue != powerReq)
                Debug.LogWarning($"MoveLevel3ToGrayMap: o elevador do Nível 2 já tinha um requisito ({req.objectReferenceValue.name}); foi trocado pela energia do Nível 3.");
            req.objectReferenceValue = powerReq;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        if (button != null) SetString(button, "blockedPrompt", "Sem energia");

        RewireCharacters(general, l3);
        WarnOverlaps(gray, l3, level2);

        EditorSceneManager.CloseScene(source, false); // fecha a Level3_Blackout SEM gravar (não muda)
        EditorSceneManager.MarkSceneDirty(gray);
        EditorSceneManager.SaveScene(gray);
        Selection.activeGameObject = l3;
        Debug.Log("MoveLevel3ToGrayMap: Nível 3 na GrayMap. Falta fazer Bake no NavMeshSurface do Level3(Blackout).", l3);
    }

    // =====================================================================
    // Poço por baixo do elevador de saída do Nível 3 (como os dos outros níveis)
    // =====================================================================

    private const string ExitShaftName = "ExitShaft (poço do elevador de saída)";
    // Espaço local do Nível 3: cabine em (46, 0, 103) rodada -90°, medida no prefab ~3.4 m (X) x 4.4 m (Z); desce 12 m.
    // O poço fica só com o tamanho da cabine (+ 10 cm de folga).
    private const float ShaftX0 = 44.4f, ShaftX1 = 48.0f, ShaftZ0 = 100.9f, ShaftZ1 = 105.5f, ShaftBottom = -13f;
    // Primeira versão (buraco grande, 5 x 6 m): o chão à volta da cabine é reposto
    private static readonly Rect OldHole = Rect.MinMaxRect(43.5f, 100.05f, 48.5f, 105.95f);

    // Para a cena aberta (GrayMap com o Nível 3 já lá, ou a Level3_Blackout)
    [MenuItem("RobOT/Nível 3: poço por baixo do elevador de saída")]
    public static void AddExitShaftToOpenScene()
    {
        GameObject l3 = GameObject.Find(Level3Name);
        if (l3 == null)
        {
            EditorUtility.DisplayDialog("Nível 3", $"A cena aberta não tem o '{Level3Name}'.", "OK");
            return;
        }
        AddExitShaft(l3.transform, true);
        EditorSceneManager.MarkSceneDirty(l3.scene);
        Debug.Log("Poço do elevador de saída criado. Grava a cena (Ctrl+S) e volta a fazer Bake na NavMesh.", l3);
    }

    // replace = substitui um poço que já exista. Devolve false se já existia e não era para substituir.
    private static bool AddExitShaft(Transform l3, bool replace = false)
    {
        Transform existing = FindChildStartingWith(l3, "ExitShaft");
        if (existing != null)
        {
            if (!replace) return false;
            Object.DestroyImmediate(existing.gameObject);
        }

        // 1) Buraco no chão (área da primeira versão, maior; não faz nada se já estiver feito).
        //    O chão à volta da cabine é reposto abaixo, como parte do poço. A caixa não chega às paredes.
        CutGeometry(l3, "Level3_Walls", FromMinMax(
            new Vector3(OldHole.xMin, -0.05f, OldHole.yMin), new Vector3(OldHole.xMax, 0.05f, OldHole.yMax)));

        // 2) Poço: 4 paredes viradas para dentro + fundo, com colliders finos por trás
        Transform walls = FindChildStartingWith(l3, "Level3_Walls");
        Transform parent = walls != null ? walls.parent : l3;
        var positions = new List<Vector3>();
        var faces = new List<Face>();
        var go = new GameObject(ExitShaftName);
        go.transform.SetParent(parent, false);
        int ground = LayerMask.NameToLayer("Ground");
        if (ground >= 0) go.layer = ground;

        float cx = (ShaftX0 + ShaftX1) / 2f, cz = (ShaftZ0 + ShaftZ1) / 2f, cy = ShaftBottom / 2f, h = -ShaftBottom;
        float w = ShaftX1 - ShaftX0, d = ShaftZ1 - ShaftZ0;
        ShaftFace(go, positions, faces, Vector3.right, new Vector3(ShaftX0, cy, cz), new Vector3(0f, h, d));
        ShaftFace(go, positions, faces, Vector3.left, new Vector3(ShaftX1, cy, cz), new Vector3(0f, h, d));
        ShaftFace(go, positions, faces, Vector3.forward, new Vector3(cx, cy, ShaftZ0), new Vector3(w, h, 0f));
        ShaftFace(go, positions, faces, Vector3.back, new Vector3(cx, cy, ShaftZ1), new Vector3(w, h, 0f));
        ShaftFace(go, positions, faces, Vector3.up, new Vector3(cx, ShaftBottom, cz), new Vector3(w, 0f, d));

        // Chão à volta da cabine (entre o buraco antigo e o poço): só fica aberto o espaço do elevador
        var oldHole = FromMinMax(new Vector3(OldHole.xMin, -0.001f, OldHole.yMin), new Vector3(OldHole.xMax, 0.001f, OldHole.yMax));
        var shaft = FromMinMax(new Vector3(ShaftX0, -1f, ShaftZ0), new Vector3(ShaftX1, 1f, ShaftZ1));
        foreach (Bounds piece in Subtract(oldHole, shaft, 1))
            ShaftFace(go, positions, faces, Vector3.up, new Vector3(piece.center.x, 0f, piece.center.z),
                new Vector3(piece.size.x, 0f, piece.size.z));

        ProBuilderMesh pb = ProBuilderMesh.Create(positions, faces);
        pb.gameObject.name = "ExitShaft_Walls";
        pb.transform.SetParent(go.transform, false);
        if (ground >= 0) pb.gameObject.layer = ground;
        pb.GetComponent<MeshRenderer>().sharedMaterial = BuiltinMaterials.defaultMaterial;
        pb.ToMesh();
        pb.Refresh();
        return true;
    }

    private static void ShaftFace(GameObject collidersGo, List<Vector3> positions, List<Face> faces,
        Vector3 normal, Vector3 center, Vector3 size)
    {
        AddQuad(positions, faces, normal, center, size);
        var box = collidersGo.AddComponent<BoxCollider>();
        Vector3 abs = new Vector3(Mathf.Abs(normal.x), Mathf.Abs(normal.y), Mathf.Abs(normal.z));
        box.size = size + abs * 0.2f;
        box.center = center - normal * 0.1f;
    }

    // =====================================================================
    // Personagens da GrayMap
    // =====================================================================

    private static void RewireCharacters(GameObject general, GameObject l3)
    {
        ControllableCharacter rob = null, ot = null;
        foreach (ControllableCharacter c in general.GetComponentsInChildren<ControllableCharacter>(true))
        {
            if (c.name == "Rob") rob = c;
            else if (c.name == "OT") ot = c;
        }
        if (rob == null || ot == null)
        {
            Debug.LogError("MoveLevel3ToGrayMap: não encontrei o Rob e/ou o OT no GeneralObjects.");
            return;
        }
        RobotPowerUp otPower = ot.GetComponent<RobotPowerUp>();

        // Só o Rob apanha a lanterna e a bateria
        foreach (ModulePickup p in l3.GetComponentsInChildren<ModulePickup>(true)) SetArray(p, "onlyFor", rob);
        foreach (OTBattery b in l3.GetComponentsInChildren<OTBattery>(true)) SetArray(b, "onlyFor", rob);

        // O apagão desliga o O.T da GrayMap
        foreach (BlackoutTrigger b in l3.GetComponentsInChildren<BlackoutTrigger>(true)) SetRef(b, "ot", otPower);

        // O.T sem bateria: deixa de seguir e de se mexer (lista vazia na GrayMap)
        if (otPower != null)
        {
            var so = new SerializedObject(otPower);
            SerializedProperty list = so.FindProperty("enableOnPowerUp");
            if (list.arraySize == 0)
            {
                var follow = ot.GetComponent<FollowInput>();
                var moverC = ot.GetComponent<PlayerMover>();
                var items = new List<Object>();
                if (follow != null) items.Add(follow);
                if (moverC != null) items.Add(moverC);
                list.arraySize = items.Count;
                for (int i = 0; i < items.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        // Bateria: "tomada" no O.T (no GameObject do collider, onde o PlayerInteractor procura)
        Collider body = null;
        foreach (Collider c in ot.GetComponentsInChildren<Collider>(true)) if (!c.isTrigger) { body = c; break; }
        GameObject host = body != null ? body.gameObject : ot.gameObject;
        foreach (OTBatterySocket s in ot.GetComponentsInChildren<OTBatterySocket>(true)) Object.DestroyImmediate(s);
        var socket = host.AddComponent<OTBatterySocket>();
        SetRef(socket, "ot", otPower);
        SetRef(socket, "battery", l3.GetComponentInChildren<OTBattery>(true));
        Transform req = FindChildStartingWith(l3.transform, "Requirement_OTHasBattery");
        if (req != null) SetRef(req.GetComponent<ActivationRequirement>(), "sourceBehaviour", socket);

        // Som de bateria fraca no O.T
        Transform oldSound = FindChildStartingWith(ot.transform, "LowBatterySound");
        if (oldSound != null) Object.DestroyImmediate(oldSound.gameObject);
        var soundGo = new GameObject("LowBatterySound");
        soundGo.transform.SetParent(ot.transform, false);
        var low = soundGo.AddComponent<AudioSource>();
        low.playOnAwake = false;
        low.spatialBlend = 1f;
        low.reverbZoneMix = 0f;
        low.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/OT/OT_sem_bateria.mp3");
        low.pitch = 1.35f;
        low.volume = 0.7f;
        foreach (PowerWarningTrigger w in l3.GetComponentsInChildren<PowerWarningTrigger>(true)) SetRef(w, "otLowBattery", low);

        // Checkpoints: o manager da GrayMap
        var manager = Object.FindFirstObjectByType<CheckpointManager>();
        foreach (Checkpoint c in l3.GetComponentsInChildren<Checkpoint>(true)) SetRef(c, "manager", manager);
    }

    // =====================================================================
    // Recortar geometria (faces do ProBuilder + BoxColliders) por uma caixa
    // =====================================================================

    // box em espaço local de 'root'. Tira das faces/colliders a parte que fica dentro da caixa.
    private static void CutGeometry(Transform root, string meshName, Bounds box)
    {
        Transform meshT = FindChildStartingWith(root, meshName);
        var mesh = meshT != null ? meshT.GetComponent<ProBuilderMesh>() : null;
        if (mesh == null) { Debug.LogWarning($"MoveLevel3ToGrayMap: não encontrei '{meshName}'."); return; }

        Bounds meshBox = ToLocal(root, mesh.transform, box);
        CutMesh(mesh, meshBox);

        Transform colliders = meshT.parent != null ? meshT.parent.Find("Colliders") : null;
        if (colliders != null) CutColliders(colliders.gameObject, ToLocal(root, colliders, box));
    }

    private static void CutMesh(ProBuilderMesh mesh, Bounds box)
    {
        IList<Vector3> pos = mesh.positions;
        var positions = new List<Vector3>();
        var faces = new List<Face>();
        int cut = 0;

        foreach (Face f in mesh.faces)
        {
            var distinct = new List<Vector3>();
            foreach (int i in f.distinctIndexes) distinct.Add(pos[i]);
            Bounds fb = new Bounds(distinct[0], Vector3.zero);
            foreach (Vector3 p in distinct) fb.Encapsulate(p);

            int n = ThinAxis(fb.size);
            bool rect = distinct.Count == 4 && fb.size[n] < 0.001f;
            if (!rect || !Overlaps(fb, box, n))
            {
                // Fica como estava
                var map = new Dictionary<int, int>();
                var idx = new List<int>();
                foreach (int i in f.indexes)
                {
                    if (!map.TryGetValue(i, out int ni)) { ni = positions.Count; positions.Add(pos[i]); map[i] = ni; }
                    idx.Add(ni);
                }
                faces.Add(new Face(idx.ToArray()));
                continue;
            }

            int[] t = new List<int>(f.indexes).ToArray();
            Vector3 normal = Vector3.Cross(pos[t[1]] - pos[t[0]], pos[t[2]] - pos[t[0]]);
            Vector3 axis = Vector3.zero;
            axis[n] = Mathf.Sign(normal[n]);
            cut++;
            foreach (Bounds piece in Subtract(fb, box, n)) AddQuad(positions, faces, axis, piece.center, piece.size);
        }

        if (cut == 0) return;
        mesh.RebuildWithPositionsAndFaces(positions, faces);
        mesh.ToMesh();
        mesh.Refresh();
        Debug.Log($"MoveLevel3ToGrayMap: '{mesh.name}': {cut} face(s) recortada(s).");
    }

    private static void CutColliders(GameObject go, Bounds box)
    {
        var toAdd = new List<Bounds>();
        int cut = 0;
        foreach (BoxCollider c in go.GetComponents<BoxCollider>())
        {
            var cb = new Bounds(c.center, c.size);
            int n = ThinAxis(cb.size);
            if (!Overlaps(cb, box, n)) continue;
            toAdd.AddRange(Subtract(cb, box, n));
            Object.DestroyImmediate(c);
            cut++;
        }
        foreach (Bounds b in toAdd)
        {
            var c = go.AddComponent<BoxCollider>();
            c.center = b.center;
            c.size = b.size;
        }
        if (cut > 0) Debug.Log($"MoveLevel3ToGrayMap: '{go.name}' ({go.transform.parent?.parent?.name}): {cut} collider(s) recortado(s).");
    }

    // Partes de 'r' fora de 'box', nos dois eixos que não são o eixo fino n (no eixo n fica igual)
    private static List<Bounds> Subtract(Bounds r, Bounds box, int n)
    {
        int a = (n + 1) % 3, b = (n + 2) % 3;
        var result = new List<Bounds>();
        float a0 = r.min[a], a1 = r.max[a], b0 = r.min[b], b1 = r.max[b];
        float A0 = Mathf.Max(a0, box.min[a]), A1 = Mathf.Min(a1, box.max[a]);
        float B0 = Mathf.Max(b0, box.min[b]), B1 = Mathf.Min(b1, box.max[b]);

        void Add(float x0, float x1, float y0, float y1)
        {
            if (x1 - x0 < 0.01f || y1 - y0 < 0.01f) return;
            Vector3 min = r.min, max = r.max;
            min[a] = x0; max[a] = x1; min[b] = y0; max[b] = y1;
            result.Add(FromMinMax(min, max));
        }

        Add(a0, A0, b0, b1);   // antes
        Add(A1, a1, b0, b1);   // depois
        Add(A0, A1, b0, B0);   // por baixo
        Add(A0, A1, B1, b1);   // por cima
        return result;
    }

    private static bool Overlaps(Bounds r, Bounds box, int n)
    {
        const float eps = 0.01f;
        for (int i = 0; i < 3; i++)
        {
            if (i == n)
            {
                if (r.max[i] < box.min[i] - eps || r.min[i] > box.max[i] + eps) return false; // o plano tem de cair na caixa
            }
            else if (r.max[i] <= box.min[i] + eps || r.min[i] >= box.max[i] - eps) return false;
        }
        return true;
    }

    private static int ThinAxis(Vector3 s) => s.x <= s.y && s.x <= s.z ? 0 : (s.y <= s.z ? 1 : 2);

    // Igual ao construtor dos níveis: quad virado para "normal"
    private static void AddQuad(List<Vector3> positions, List<Face> faces, Vector3 normal, Vector3 center, Vector3 size)
    {
        Vector3 u = Mathf.Abs(normal.x) > 0.5f ? Vector3.forward : Vector3.right;
        Vector3 v = Vector3.Cross(u, normal);
        float hu = Mathf.Abs(Vector3.Dot(size, u)) / 2f;
        float hv = Mathf.Abs(Vector3.Dot(size, v)) / 2f;
        int i = positions.Count;
        positions.Add(center - u * hu - v * hv);
        positions.Add(center + u * hu - v * hv);
        positions.Add(center - u * hu + v * hv);
        positions.Add(center + u * hu + v * hv);
        faces.Add(new Face(new[] { i, i + 2, i + 1, i + 2, i + 3, i + 1 }));
    }

    private static Bounds ToLocal(Transform from, Transform to, Bounds box)
    {
        Vector3 a = to.InverseTransformPoint(from.TransformPoint(box.min));
        Vector3 b = to.InverseTransformPoint(from.TransformPoint(box.max));
        return FromMinMax(Vector3.Min(a, b), Vector3.Max(a, b));
    }

    private static Bounds FromMinMax(Vector3 min, Vector3 max)
    {
        var b = new Bounds();
        b.SetMinMax(min, max);
        return b;
    }

    // =====================================================================
    // Avisos e auxiliares
    // =====================================================================

    // Avisa se alguma coisa dos outros níveis fica dentro do Nível 3
    private static void WarnOverlaps(Scene gray, GameObject l3, GameObject level2)
    {
        Transform walls = FindChildStartingWith(l3.transform, "Level3_Walls");
        if (walls == null) return;
        Bounds l3b = walls.GetComponent<Renderer>().bounds;
        Transform exit = FindChildStartingWith(level2.transform, L2ExitElevatorPrefix);
        int count = 0;
        foreach (GameObject root in gray.GetRootGameObjects())
        {
            if (root == l3 || root.name == "GeneralObjects") continue;
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name.StartsWith("Level2_Walls")) continue;
                if (exit != null && r.transform.IsChildOf(exit)) continue; // o elevador que desce para o Nível 3
                if (r.GetComponent<ProBuilderMesh>() != null && r.bounds.size.magnitude > 60f) continue; // cascas gigantes
                if (!l3b.Intersects(r.bounds)) continue;
                if (count++ < 10) Debug.LogWarning($"MoveLevel3ToGrayMap: '{r.name}' ({root.name}) pode estar dentro do Nível 3.", r);
            }
        }
        if (count == 0) Debug.Log("MoveLevel3ToGrayMap: nada dos outros níveis dentro da caixa do Nível 3.");
    }

    private static GameObject FindRoot(Scene scene, string name)
    {
        foreach (GameObject g in scene.GetRootGameObjects()) if (g.name == name) return g;
        return null;
    }

    private static Transform FindChildStartingWith(Transform root, string prefix)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            if (t != root && t.name.StartsWith(prefix)) return t;
        return null;
    }

    private static void SetRef(Object target, string field, Object value)
    {
        if (target == null) return;
        var so = new SerializedObject(target);
        SerializedProperty p = so.FindProperty(field);
        if (p == null) { Debug.LogWarning($"MoveLevel3ToGrayMap: '{target.name}' não tem '{field}'."); return; }
        p.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetArray(Object target, string field, Object single)
    {
        var so = new SerializedObject(target);
        SerializedProperty p = so.FindProperty(field);
        if (p == null) return;
        p.arraySize = 1;
        p.GetArrayElementAtIndex(0).objectReferenceValue = single;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetString(Object target, string field, string value)
    {
        var so = new SerializedObject(target);
        SerializedProperty p = so.FindProperty(field);
        if (p == null) return;
        p.stringValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
