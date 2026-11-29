using UnityEngine;

/// <summary>
/// Mostra o contorno (outline) numa caixa enquanto está agarrada pelo braço magnético.
/// Escreve o valor só NESTA caixa (MaterialPropertyBlock), nunca no asset do material, que é
/// partilhado por todas as caixas do mesmo material. Reage ao evento GrabbedChanged do
/// MaterialObject, sem Update.
/// </summary>
[RequireComponent(typeof(MaterialObject))]
public class ChangeOutline : MonoBehaviour
{
    // Nome da propriedade tal como está no Shader Graph (com um só "b")
    private static readonly int IsGrabbedId = Shader.PropertyToID("_IsGrabed");

    private MaterialObject box;
    private Renderer[] renderers;
    private MaterialPropertyBlock block;

    private void Awake()
    {
        box = GetComponent<MaterialObject>();
        renderers = GetComponentsInChildren<MeshRenderer>();
        block = new MaterialPropertyBlock();
    }

    private void OnEnable()
    {
        box.GrabbedChanged += SetOutline;
        SetOutline(box.IsGrabbed); // estado inicial
    }

    private void OnDisable()
    {
        box.GrabbedChanged -= SetOutline;
    }

    private void SetOutline(bool grabbed)
    {
        foreach (Renderer renderer in renderers)
        {
            renderer.GetPropertyBlock(block);
            block.SetFloat(IsGrabbedId, grabbed ? 1f : 0f);
            renderer.SetPropertyBlock(block);
        }
    }
}