using UnityEditor;
using UnityEngine;
using UnityEngine.ProBuilder;

public static class FixSharedVertices
{
    [MenuItem("Tools/Fix Shared Vertices")]
    static void Fix()
    {
        ProBuilderMesh mesh = Selection.activeGameObject.GetComponent<ProBuilderMesh>();

        // volta a agrupar os vertices que estao na mesma posicao
        mesh.sharedVertices = SharedVertex.GetSharedVerticesWithPositions(mesh.positions);
        mesh.ToMesh();
        mesh.Refresh();

        EditorUtility.SetDirty(mesh);
    }
}