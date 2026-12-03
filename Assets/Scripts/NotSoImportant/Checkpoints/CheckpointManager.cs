using System;
using UnityEngine;

/// <summary>
/// Um no mapa. Guarda qual é o checkpoint atual e faz reaparecer as personagens lá.
/// Antes de qualquer checkpoint ser pisado, usa o checkpoint inicial (se houver) ou as
/// posições em que o Rob e o O.T começaram o jogo.
/// Quem usa: KillZone (quem cai volta aqui) e ResetLevelManager (reinício de sala).
/// </summary>
public class CheckpointManager : MonoBehaviour
{
    [SerializeField] private ResettableTransform rob;
    [SerializeField] private ResettableTransform ot;
    [Tooltip("Opcional: checkpoint onde o jogo começa.")]
    [SerializeField] private Checkpoint startCheckpoint;

    private Vector3 robStartPosition, otStartPosition;
    private Quaternion robStartRotation, otStartRotation;

    public Checkpoint Current { get; private set; }
    public event Action<Checkpoint> CheckpointChanged; // para UI ("Checkpoint!"), sons, etc.

    private void Start()
    {
        if (rob != null) { robStartPosition = rob.transform.position; robStartRotation = rob.transform.rotation; }
        if (ot != null) { otStartPosition = ot.transform.position; otStartRotation = ot.transform.rotation; }
        if (startCheckpoint != null) SetCurrent(startCheckpoint);
    }

    public void SetCurrent(Checkpoint checkpoint)
    {
        if (checkpoint == null || checkpoint == Current) return;

        if (Current != null) Current.SetActive(false);
        Current = checkpoint;
        Current.SetActive(true);

        Debug.Log($"Checkpoint: {checkpoint.name}", checkpoint);
        CheckpointChanged?.Invoke(checkpoint);
    }

    // Só a personagem que "morreu" volta; a outra fica onde está (não estraga o puzzle)
    public bool Respawn(ResettableTransform character)
    {
        if (character == null) return false;
        if (character == rob) return MoveRob();
        if (character == ot) return MoveOT(true);
        return false; // não é uma das personagens deste manager
    }

    // Reinício de sala: as duas voltam ao checkpoint
    public void RespawnAll()
    {
        MoveRob();
        MoveOT(false);
    }

    private bool MoveRob()
    {
        if (rob == null) return false;
        if (Current != null) rob.MoveTo(Current.SpawnRob.position, Current.SpawnRob.rotation);
        else rob.MoveTo(robStartPosition, robStartRotation);
        return true;
    }

    // mustMove = o O.T caiu e TEM de ir para algum lado, mesmo que o checkpoint não tenha SpawnOT
    private bool MoveOT(bool mustMove)
    {
        if (ot == null) return false;
        if (Current == null) { ot.MoveTo(otStartPosition, otStartRotation); return true; }

        if (Current.SpawnOT != null)
        {
            ot.MoveTo(Current.SpawnOT.position, Current.SpawnOT.rotation);
            return true;
        }

        if (!mustMove) return false; // reinício de sala: este checkpoint não mexe no O.T

        // Sem SpawnOT: aparece ao lado do spawn do Rob
        Transform s = Current.SpawnRob;
        ot.MoveTo(s.position + s.right * 1f, s.rotation);
        return true;
    }
}
