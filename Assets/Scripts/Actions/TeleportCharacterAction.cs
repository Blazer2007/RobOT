using UnityEngine;

/// <summary>
/// Ação: teleporta UMA personagem para um ponto fixo da cena.
/// Ex.: quando o tempo do nível 2 acaba e os puzzles reiniciam (as portas fecham), o O.T volta
/// à porta do primeiro puzzle para não ficar preso numa sala fechada. O Rob fica onde está.
/// Ao contrário do RespawnAction, não depende do checkpoint atual nem de quem provocou o evento:
/// move sempre a personagem escolhida para o destino escolhido.
/// </summary>
public class TeleportCharacterAction : MonoBehaviour, IAction
{
    [SerializeField] private ResettableTransform character; 
    [SerializeField] private Transform destination;          

    public void Execute(GameObject instigator)
    {
        if (character == null || destination == null)
        {
            Debug.LogWarning($"{name}: falta a personagem ou o destino.", this);
            return;
        }

        character.MoveTo(destination.position, destination.rotation);
    }
}