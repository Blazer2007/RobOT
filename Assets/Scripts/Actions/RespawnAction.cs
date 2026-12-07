using UnityEngine;

/// <summary>
/// Ação: faz a personagem que provocou o evento voltar ao checkpoint atual (como a KillZone).
/// - Instigador é uma personagem: só essa volta (a outra fica onde está, para não estragar o puzzle).
/// - Instigador é outra coisa (ex.: uma caixa): ignora.
/// - Sem instigador (a fonte não o sabe): as duas voltam ao checkpoint.
/// </summary>
public class RespawnAction : MonoBehaviour, IAction
{
    private CheckpointManager checkpoints;

    private void Awake() => checkpoints = FindFirstObjectByType<CheckpointManager>();

    public void Execute(GameObject instigator)
    {
        Debug.Log($"{name}: RespawnAction.Execute({instigator?.name ?? "null"})", this);
        if (checkpoints == null)
        {
            Debug.LogWarning($"{name}: sem CheckpointManager na cena.", this);
            return;
        }

        if (instigator == null)
        {
            checkpoints.RespawnAll();
            return;
        }

        if (!instigator.TryGetComponent<IControllable>(out _)) return; // não é uma personagem
        if (!instigator.TryGetComponent(out ResettableTransform resettable)) return;

        checkpoints.Respawn(resettable);
    }
}
