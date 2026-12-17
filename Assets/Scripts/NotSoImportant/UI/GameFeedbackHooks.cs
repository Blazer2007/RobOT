using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Liga eventos do jogo a mensagens curtas (GameMessages), sem os scripts do jogo saberem da UI:
///  - checkpoint novo -> "Checkpoint"
///  - O.T desliga / liga -> "O.T sem bateria" / "O.T ligado"
///  - porta abre longe ou fora do ecrã -> "Uma porta abriu"
/// Encontra tudo sozinho na cena. Ignora o que acontece nos primeiros segundos (estado inicial).
/// </summary>
public class GameFeedbackHooks : MonoBehaviour
{
    [SerializeField] private float startupGrace = 0.5f;

    private readonly List<Action> unsubscribe = new List<Action>();
    private readonly Dictionary<Door, float> lastAnnounced = new Dictionary<Door, float>();
    private ControllableCharacter[] characters = new ControllableCharacter[0];
    private float startTime;

    private bool Ready => Time.time - startTime >= startupGrace;

    private void Start()
    {
        startTime = Time.time;
        characters = FindObjectsByType<ControllableCharacter>(FindObjectsSortMode.None);

        foreach (CheckpointManager manager in FindObjectsByType<CheckpointManager>(FindObjectsSortMode.None))
        {
            CheckpointManager m = manager;
            Action<Checkpoint> onChanged = _ => Post("Checkpoint");
            m.CheckpointChanged += onChanged;
            unsubscribe.Add(() => { if (m != null) m.CheckpointChanged -= onChanged; });
        }

        foreach (RobotPowerUp power in FindObjectsByType<RobotPowerUp>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            RobotPowerUp p = power;
            Action off = () => Post("O.T sem bateria");
            Action on = () => Post("O.T ligado");
            p.PoweredOff += off;
            p.PoweredOn += on;
            unsubscribe.Add(() => { if (p != null) { p.PoweredOff -= off; p.PoweredOn -= on; } });
        }

        foreach (Door door in FindObjectsByType<Door>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Door d = door;
            Action<bool> onDoor = open => OnDoor(d, open);
            d.OpenStateChanged += onDoor;
            unsubscribe.Add(() => { if (d != null) d.OpenStateChanged -= onDoor; });
        }
    }

    private void OnDestroy()
    {
        foreach (Action a in unsubscribe) a();
        unsubscribe.Clear();
    }

    private void Post(string text)
    {
        if (Ready) GameMessages.Show(text);
    }

    private void OnDoor(Door door, bool open)
    {
        if (!open || !Ready || door == null) return;
        Transform player = Controlled();
        float distance = player != null ? Vector3.Distance(player.position, door.transform.position) : float.MaxValue;
        float since = lastAnnounced.TryGetValue(door, out float last) ? Time.time - last : float.MaxValue;
        if (!DoorAnnounceRule.ShouldAnnounce(open, distance, OnScreen(door), since)) return;
        lastAnnounced[door] = Time.time;
        GameMessages.Show("Uma porta abriu");
    }

    private Transform Controlled()
    {
        foreach (ControllableCharacter c in characters)
            if (c != null && c.IsControlled) return c.transform;
        return null;
    }

    // A porta está à frente da câmara e dentro do ecrã?
    private static bool OnScreen(Door door)
    {
        Camera cam = Camera.main;
        if (cam == null) return false;
        Vector3 v = cam.WorldToViewportPoint(door.transform.position);
        return v.z > 0f && v.x > 0f && v.x < 1f && v.y > 0f && v.y < 1f;
    }
}
