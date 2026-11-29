using UnityEngine;

public class ChangeOutline : MonoBehaviour
{
    [SerializeField] private MaterialObject outlineShaderMaterial;
    private void Awake()
    {
        outlineShaderMaterial = GetComponent<MaterialObject>();
    }
    private void Update()
    {
        if (outlineShaderMaterial.IsGrabbed) 
        {
            outlineShaderMaterial.material.MaterialVisual.SetInteger("_IsGrabed", 1);
        }

    }
}
