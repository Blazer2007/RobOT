using UnityEngine;

/// <summary>
/// Descobre que energia gasta uma personagem: a dela (EnergySupply na própria personagem) ou, se não
/// tiver, a partilhada da cena. Devolve null se não houver nenhuma: nesse caso nada custa energia.
/// </summary>
public static class EnergyLocator
{
    public static IEnergySupply For(GameObject user)
    {
        EnergySupply own = user != null ? user.GetComponentInParent<EnergySupply>() : null;
        if (own != null) return own.Pool;

        EnergySupply shared = Object.FindFirstObjectByType<EnergySupply>();
        return shared != null ? shared.Pool : null;
    }
}
