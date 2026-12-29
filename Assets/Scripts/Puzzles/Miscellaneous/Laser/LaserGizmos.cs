using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Desenha um laser em gizmos: vermelho = troço visível (com a grossura da deteção),
/// amarelo = troço tapado. Só desenha: quem calcula os troços é o próprio laser (ILaserPreview).
/// </summary>
public static class LaserGizmos
{
    private static readonly List<LaserSegment> segments = new List<LaserSegment>();

    public static void Draw(ILaserPreview laser, Vector3 position, Quaternion rotation, float length)
    {
        Physics.SyncTransforms(); // para contar com caixas acabadas de mover no editor
        laser.GetPreview(position, rotation, length, segments, out Vector3 start, out Vector3 direction);

        float cursor = 0f;
        foreach (LaserSegment segment in segments)
        {
            DrawBlocked(start, direction, cursor, segment.Start);
            DrawTube(start + direction * segment.Start, start + direction * segment.End, laser.DetectionRadius);
            cursor = segment.End;
        }
        DrawBlocked(start, direction, cursor, length);
    }

    private static void DrawBlocked(Vector3 start, Vector3 direction, float from, float to)
    {
        if (to - from < 0.001f) return;
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(start + direction * from, start + direction * to);
    }

    // Quatro linhas à volta do feixe e uma esfera em cada ponta mostram a grossura
    private static void DrawTube(Vector3 from, Vector3 to, float radius)
    {
        Gizmos.color = Color.red;
        Quaternion look = Quaternion.LookRotation(to - from);
        Vector3 up = look * Vector3.up * radius;
        Vector3 right = look * Vector3.right * radius;

        Gizmos.DrawLine(from + up, to + up);
        Gizmos.DrawLine(from - up, to - up);
        Gizmos.DrawLine(from + right, to + right);
        Gizmos.DrawLine(from - right, to - right);
        Gizmos.DrawWireSphere(from, radius);
        Gizmos.DrawWireSphere(to, radius);
    }
}
