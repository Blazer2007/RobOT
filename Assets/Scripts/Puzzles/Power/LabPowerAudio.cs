using UnityEngine;

/// <summary>
/// Sons que dependem da energia (ex.: música do elevador): param no apagão e voltam ao religar.
/// </summary>
public class LabPowerAudio : MonoBehaviour
{
    [SerializeField] private LabPower power;
    [Tooltip("Vazio = os AudioSource deste objeto e dos filhos.")]
    [SerializeField] private AudioSource[] sources;

    private void Awake()
    {
        if (sources == null || sources.Length == 0) sources = GetComponentsInChildren<AudioSource>(true);
        if (power == null) power = FindFirstObjectByType<LabPower>();
        if (power == null) Debug.LogError($"{name}: falta o LabPower.", this);
    }

    private void OnEnable()
    {
        if (power != null) power.ActivationChanged += Apply;
    }

    private void OnDisable()
    {
        if (power != null) power.ActivationChanged -= Apply;
    }

    private void Apply(bool powered)
    {
        foreach (AudioSource s in sources)
        {
            if (s == null || s.clip == null) continue;
            if (powered && !s.isPlaying) s.Play();
            else if (!powered) s.Stop();
        }
    }
}
