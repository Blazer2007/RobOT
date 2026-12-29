using UnityEngine;
using static UnityEngine.Rendering.HableCurve;

public class ChangeColor : MonoBehaviour, IActivatable
{
    public bool IsOn { get; private set; }
    private Material material;
    private Color color => IsOn ? Color.green : Color.red;

    private void Awake()
    {
        material = GetComponent<Renderer>().material;
        material.color = color;
    }
    public void SetOn(bool on)
    {
        if (on == IsOn) return;

        IsOn = on;
    }
    private void Update()
    {
        material.color = color;
    }
}
