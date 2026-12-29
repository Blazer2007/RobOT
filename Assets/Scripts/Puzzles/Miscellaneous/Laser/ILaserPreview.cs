using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Um laser que sabe calcular os seus troços visíveis numa posição qualquer, sem estar a correr.
/// Permite à LaserWall pré-visualizar no editor as linhas que só cria em jogo.
/// </summary>
public interface ILaserPreview
{
    float DetectionRadius { get; }

    void GetPreview(Vector3 position, Quaternion rotation, float length,
                    List<LaserSegment> result, out Vector3 start, out Vector3 direction);
}
