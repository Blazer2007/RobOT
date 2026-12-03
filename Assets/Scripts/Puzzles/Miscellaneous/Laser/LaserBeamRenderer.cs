using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Desenha o laser (um LineRenderer por troço visível). Só apresentação: escuta o LaserBeam
/// e não faz nenhuma conta nem deteção.
/// </summary>
[RequireComponent(typeof(LaserBeam))]
public class LaserBeamRenderer : MonoBehaviour
{
    [SerializeField] private float laserWidth = 0.04f;
    [SerializeField] private Material laserMaterial;
    [SerializeField] private Color laserColor = Color.red;

    private readonly List<LineRenderer> lines = new List<LineRenderer>();
    private LaserBeam beam;

    private void Awake() => beam = GetComponent<LaserBeam>();

    private void OnEnable() => beam.SegmentsChanged += OnSegmentsChanged;

    private void OnDisable()
    {
        beam.SegmentsChanged -= OnSegmentsChanged;
        foreach (LineRenderer line in lines) line.enabled = false;
    }

    private void OnSegmentsChanged(LaserBeam source, IReadOnlyList<LaserSegment> segments)
    {
        Vector3 start = source.StartPoint;
        Vector3 direction = source.Direction;

        for (int i = 0; i < segments.Count; i++)
        {
            LineRenderer line = GetLine(i);
            line.enabled = true;
            line.SetPosition(0, start + direction * segments[i].Start);
            line.SetPosition(1, start + direction * segments[i].End);
        }

        // Esconde os troços que já não são precisos
        for (int i = segments.Count; i < lines.Count; i++)
            lines[i].enabled = false;
    }

    private LineRenderer GetLine(int index)
    {
        while (lines.Count <= index) lines.Add(CreateLine());
        return lines[index];
    }

    private LineRenderer CreateLine()
    {
        var segment = new GameObject("LaserSegment");
        segment.transform.SetParent(transform);

        LineRenderer line = segment.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.positionCount = 2;
        line.startWidth = laserWidth;
        line.endWidth = laserWidth;
        line.material = laserMaterial;
        line.startColor = laserColor;
        line.endColor = laserColor;
        return line;
    }
}
