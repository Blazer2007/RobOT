using UnityEngine;
using static UnityEngine.Rendering.HableCurve;
using System;

public class ChangeColor : MonoBehaviour, IActivatable, IActivationSource
{
    public bool IsOn { get; private set; }
    public bool IsActive { get; private set; }
    private Material material;
    private Color color => IsOn ? Color.green : Color.red;
    public event Action<bool> ActivationChanged;
    private void Awake()
    {
        material = GetComponent<Renderer>().material;
        material.color = color;
    }
    public void SetOn(bool on)
    {
        if (on == IsOn) return;
        ActivationChanged?.Invoke(on);
        IsActive = on;
        IsOn = on;
    }
    private void Update()
    {
        material.color = color;
    }
}
