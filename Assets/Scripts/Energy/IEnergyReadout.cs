using System;

/// <summary>Só leitura da energia: o que a barra do HUD precisa de saber (ISP).</summary>
public interface IEnergyReadout
{
    float Current { get; }
    float Max { get; }
    float Normalized { get; }   // 0 a 1
    bool IsEmpty { get; }
    bool IsFull { get; }

    event Action<float, float> Changed; // (atual, máxima)
    event Action Depleted;              // chegou a zero ao gastar
    event Action Denied;                // tentaram gastar sem energia suficiente
}
