using UnityEngine;

/// <summary>
/// Som da porta a abrir/fechar (ouve o Door.OpenStateChanged).
/// </summary>
[RequireComponent(typeof(Door))]
public class DoorSound : MonoBehaviour
{
    [SerializeField] private AudioClip openSound;
    [Tooltip("Vazio = o som de abrir, com o tom mais baixo.")]
    [SerializeField] private AudioClip closeSound;
    [SerializeField, Range(0f, 1f)] private float volume = 0.8f;

    private Door door;

    private void Awake() => door = GetComponent<Door>();

    private void OnEnable() => door.OpenStateChanged += Play;

    private void OnDisable() => door.OpenStateChanged -= Play;

    private void Play(bool open)
    {
        if (Time.timeSinceLevelLoad < 0.5f) return;
        if (open) SfxPlayer.PlayAt(openSound, transform.position, volume);
        else if (closeSound != null) SfxPlayer.PlayAt(closeSound, transform.position, volume);
        else SfxPlayer.PlayAt(openSound, transform.position, volume, 0.8f);
    }
}
