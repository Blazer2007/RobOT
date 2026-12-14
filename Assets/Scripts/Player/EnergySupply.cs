using UnityEngine;

/// <summary>
/// Dono de uma barra de energia (EnergyPool). Duas formas de usar, sem mudar código:
/// - UMA na cena (num objeto vazio): a energia é partilhada pelo Rob e pelo O.T.
/// - UMA em cada personagem: cada um tem a sua. Quem gasta procura primeiro a da própria personagem.
/// O pool cria-se quando é pedido pela primeira vez, por isso a ordem dos Awake não importa.
/// </summary>
public class EnergySupply : MonoBehaviour
{
    [SerializeField][Min(1f)] private float maxEnergy = 100f;
    [SerializeField][Range(0f, 1f)] private float startRatio = 1f; // fração com que o nível começa

    private EnergyPool pool;

    public EnergyPool Pool => pool ??= new EnergyPool(maxEnergy, maxEnergy * startRatio);
}
