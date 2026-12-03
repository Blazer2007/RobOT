using System;
using System.Collections.Generic;
using UnityEngine;

public class ResetLevelManager : MonoBehaviour
{
    [SerializeField] private ResettableTransform rob;
    [SerializeField] private ResettableTransform ot;

    [SerializeField] private Transform spawnRob;
    [SerializeField] private Transform spawnOt;

    public event Action OnLevelReset;

    private List<GameObject> CreatedInGame = new List<GameObject>();

    private IResetlable[] resetlables;

    private CheckpointManager checkpoints;

    void Start()
    {
        resetlables = GetComponentsInChildren<IResetlable>();
        checkpoints = FindFirstObjectByType<CheckpointManager>();
    }

   public void RegisterSpawned(GameObject obj)
    {
        CreatedInGame.Add(obj);
    }

    // useCheckpoint = true: personagens voltam ao checkpoint atual (B / reinício normal)
    // useCheckpoint = false: vão para os spawns desta sala (cheats F2/F3 de saltar de sala)
    public void RestartLevel(bool useCheckpoint = true)
    {
        foreach (GameObject obj in CreatedInGame)
        {
            if (obj != null) Destroy(obj);
        }
        CreatedInGame.Clear();

        foreach(IResetlable r in resetlables)
        {
            // Salta só os objetos que entretanto foram destruídos
            // (antes estava "!= null", o que saltava TODOS e nada era reposto)
            if (r as UnityEngine.Object == null) continue;

            r.ResetState();
        }

        if (useCheckpoint) SpawnPlayers();
        else SpawnAtRoom();

        OnLevelReset?.Invoke();
    }

    // Com CheckpointManager no mapa, as personagens voltam ao checkpoint atual;
    // sem ele, usam os spawns fixos desta sala (como antes)
    public void SpawnPlayers()
    {
        if (checkpoints != null)
        {
            checkpoints.RespawnAll();
            return;
        }

        SpawnAtRoom();
    }

    // Spawns fixos desta sala
    public void SpawnAtRoom()
    {
        if (rob != null && spawnRob != null) rob.MoveTo(spawnRob.position, spawnRob.rotation);
        if (ot != null && spawnOt != null) ot.MoveTo(spawnOt.position, spawnOt.rotation);
    }

   
}
