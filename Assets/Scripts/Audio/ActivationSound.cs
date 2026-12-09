using UnityEngine;

/// <summary>
/// Toca um som quando uma IActivationSource ativa/desativa (alavanca, placa de pressão, sensor...).
/// Ignora o primeiro meio segundo da cena, para não tocar tudo de uma vez ao arrancar.
/// </summary>
public class ActivationSound : MonoBehaviour
{
    [Tooltip("Vazio = a IActivationSource deste objeto.")]
    [SerializeField] private MonoBehaviour sourceBehaviour;
    [SerializeField] private AudioClip onSound;
    [Tooltip("Vazio = o mesmo som de ativar, com o tom um pouco mais baixo.")]
    [SerializeField] private AudioClip offSound;
    [SerializeField, Range(0f, 1f)] private float volume = 0.8f;

    private IActivationSource source;

    private void Awake()
    {
        source = sourceBehaviour != null ? sourceBehaviour as IActivationSource : GetComponent<IActivationSource>();
        if (source == null) Debug.LogWarning($"{name}: ActivationSound sem IActivationSource.", this);
    }

    private void OnEnable()
    {
        if (source != null) source.ActivationChanged += Play;
    }

    private void OnDisable()
    {
        if (source != null) source.ActivationChanged -= Play;
    }

    private void Play(bool active)
    {
        if (Time.timeSinceLevelLoad < 0.5f) return;
        if (active) SfxPlayer.PlayAt(onSound, transform.position, volume);
        else if (offSound != null) SfxPlayer.PlayAt(offSound, transform.position, volume);
        else SfxPlayer.PlayAt(onSound, transform.position, volume, 0.85f);
    }
}
