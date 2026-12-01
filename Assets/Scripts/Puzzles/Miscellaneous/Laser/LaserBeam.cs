
using System.Collections.Generic;
using UnityEngine;

public class LaserBeam : MonoBehaviour
{
    [Header("Laser Settings")]
    [SerializeField] private float length = 10f;
    [SerializeField] private float laserWidth = 0.04f;
    [SerializeField] private float detectionRadius = 0.05f;

    [Header("Detection")]
    [SerializeField] private LayerMask obstacleMask = ~0;
    [SerializeField] private float sampleSpacing = 0.05f;

    [Header("Visual")]
    [SerializeField] private Material laserMaterial;
    [SerializeField] private Color laserColor = Color.red;

    private readonly List<LineRenderer> segments = new();

    private void Update()
    {
        UpdateLaser();
    }
    public void SetLength(float value)
    {
        length = value;
    }
    private void UpdateLaser()
    {
        Vector3 direction = transform.right;

        Vector3 start = transform.position - direction * length / 2f;

        int samples = Mathf.CeilToInt(length / sampleSpacing);

        int segmentIndex = 0;
        bool segmentOpen = false;
        Vector3 segmentStart = Vector3.zero;

        for (int i = 0; i <= samples; i++)
        {
            float distance = Mathf.Min(i * sampleSpacing, length);

            Vector3 point = start + direction * distance;

            bool blocked = Physics.CheckSphere(
                point,
                detectionRadius,
                obstacleMask,
                QueryTriggerInteraction.Ignore
            );

            if (!blocked && !segmentOpen)
            {
                segmentStart = point;
                segmentOpen = true;
            }

            bool isLast = i == samples;

            if ((blocked || isLast) && segmentOpen)
            {
                Vector3 segmentEnd = blocked
                    ? point - direction * sampleSpacing
                    : point;

                if (segmentEnd != segmentStart)
                {
                    DrawSegment(
                        segmentIndex,
                        segmentStart,
                        segmentEnd
                    );

                    segmentIndex++;
                }

                segmentOpen = false;
            }
        }

        // Hide unused segments
        for (int i = segmentIndex; i < segments.Count; i++)
        {
            segments[i].enabled = false;
        }
    }

    private void DrawSegment(
        int index,
        Vector3 start,
        Vector3 end)
    {
        while (segments.Count <= index)
        {
            GameObject segment = new GameObject("LaserSegment");

            segment.transform.SetParent(transform);

            LineRenderer line =
                segment.AddComponent<LineRenderer>();

            line.useWorldSpace = true;
            line.positionCount = 2;
            line.startWidth = laserWidth;
            line.endWidth = laserWidth;
            line.material = laserMaterial;
            line.startColor = laserColor;
            line.endColor = laserColor;

            segments.Add(line);
        }

        LineRenderer renderer = segments[index];

        renderer.enabled = true;
        renderer.SetPosition(0, start);
        renderer.SetPosition(1, end);
    }
}
