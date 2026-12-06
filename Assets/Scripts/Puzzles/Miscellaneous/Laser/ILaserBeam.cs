using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Contrato de um emissor de laser. O LaserBeamRenderer (desenha) e o LaserSensor (deteta quem
/// atravessa) só dependem disto, por isso funcionam com qualquer tipo de laser:
/// - LaserBeam: atravessa os objetos e só fica "cortado" onde eles estão.
/// - RayLaserBeam: segue numa só direção e pára no primeiro obstáculo.
/// Um laser novo é uma classe nova que implementa este contrato (OCP).
/// </summary>
public interface ILaserBeam : IActivatable
{
    Vector3 StartPoint { get; }
    Vector3 EndPoint { get; }
    Vector3 Direction { get; }
    float DetectionRadius { get; }

    // Comprimento máximo do feixe (a LaserWall usa-o para configurar todas as linhas)
    void SetLength(float value);

    // Os troços visíveis mudaram (lista vazia = desligado). A lista é reutilizada: não a guardes.
    event Action<ILaserBeam, IReadOnlyList<LaserSegment>> SegmentsChanged;
}