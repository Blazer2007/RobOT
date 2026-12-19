using Unity.VisualScripting;
using UnityEngine;

/// <summary>
/// Som de andar (Rob) / rolar (O.T): um som em loop que toca enquanto a personagem anda no chão.
/// O tom sobe um pouco com a velocidade. Sem movimento (ou O.T sem bateria, parado) fica em silêncio.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class FootstepAudio : MonoBehaviour
{
    [Tooltip("Referência ao input do jogador(PlayerInput)")]
    [SerializeField] private PlayerInput input;
    [SerializeField] private AudioClip loopClip;
    [SerializeField, Range(0f, 1f)] private float volume = 0.6f;
    [Tooltip("Velocidade (m/s) a partir da qual se ouve.")]
    [SerializeField] private float minSpeed = 0.6f;
    [Tooltip("Velocidade (m/s) a que o tom fica em 1.")]
    [SerializeField] private float normalSpeed = 4f;
    [SerializeField] private float fadeSpeed = 6f;

    private Rigidbody body;
    private IGroundedState grounded;
    private AudioSource source;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        grounded = GetComponent<IGroundedState>();

        source = gameObject.AddComponent<AudioSource>();
        source.clip = loopClip;
        source.loop = true;
        source.playOnAwake = false;
        source.spatialBlend = 1f;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = 2f;
        source.maxDistance = 25f;
        source.volume = 0f;
        source.reverbZoneMix = 0f; // sem eco: com eco parecia haver mais alguém a andar
    }

    private void Update()
    {
        if (loopClip == null) return;

        Vector3 v = body.linearVelocity;
        v.y = 0f;
        float speed = v.magnitude;
        bool onGround = grounded == null || grounded.IsGrounded;
        bool moving = onGround && speed > minSpeed && input.IsMoving;

        float target = moving ? volume : 0f;
        source.volume = Mathf.MoveTowards(source.volume, target, fadeSpeed * Time.deltaTime);
        if (moving) source.pitch = Mathf.Clamp(speed / normalSpeed, 0.8f, 1.3f);

        if (source.volume > 0f && !source.isPlaying) source.Play();
        else if (source.volume <= 0f && source.isPlaying) source.Pause();
    }
}
