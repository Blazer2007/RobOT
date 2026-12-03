using System;
using System.Collections.Generic;

/// <summary>
/// Regra do laser em lógica pura: dado quais amostras ao longo do feixe estão bloqueadas, devolve
/// os troços visíveis (o feixe fica cortado onde há objetos e continua depois deles).
/// A física (CheckSphere) fica no LaserBeam; aqui só há contas, por isso é testável sem cena.
/// </summary>
public static class LaserSegmenter
{
    private const float MinSegmentLength = 0.0001f;

    /// <param name="blocked">Uma entrada por amostra (índice 0 = início do feixe).</param>
    public static void Build(bool[] blocked, float length, float spacing, List<LaserSegment> result)
    {
        result.Clear();
        if (blocked == null || blocked.Length == 0) return;

        int lastIndex = blocked.Length - 1;
        bool open = false;
        float segmentStart = 0f;

        for (int i = 0; i <= lastIndex; i++)
        {
            float distance = Math.Min(i * spacing, length);
            bool isBlocked = blocked[i];

            if (!isBlocked && !open)
            {
                segmentStart = distance;
                open = true;
            }

            bool isLast = i == lastIndex;
            if ((isBlocked || isLast) && open)
            {
                float segmentEnd = isBlocked ? distance - spacing : distance;

                // Um troço de uma só amostra livre entre dois bloqueios não se desenha
                if (segmentEnd - segmentStart > MinSegmentLength)
                    result.Add(new LaserSegment(segmentStart, segmentEnd));

                open = false;
            }
        }
    }
}
