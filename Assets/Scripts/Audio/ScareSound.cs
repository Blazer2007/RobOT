using UnityEngine;

/// <summary>
/// Som de SUSTO: quando uma personagem entra no trigger, toca um som COM ECO, longe dela,
/// para parecer que há mais alguém no laboratório (passos atrás de ti, uma porta ao longe...).
/// - behindPlayer: o som sai X metros atrás de quem entrou (senão sai do soundPoint).
/// - onlyInBlackout: só assusta com a energia em baixo (LabPower desligado).
/// Só toca uma vez.
/// </summary>
[RequireComponent(typeof(Collider))]
public class ScareSound : MonoBehaviour
{
    [SerializeField] private AudioClip clip;
    [SerializeField, Range(0f, 1f)] private float volume = 0.7f;
    [SerializeField] private float pitch = 1f;
    [SerializeField] private bool behindPlayer = true;
    [SerializeField] private float behindDistance = 6f;
    [Tooltip("De onde vem o som quando behindPlayer está desligado (vazio = este objeto).")]
    [SerializeField] private Transform soundPoint;
    [SerializeField] private bool onlyInBlackout = true;
    [SerializeField] private LabPower power; // vazio = procura na cena

    private bool done;

    private void Reset() => GetComponent<Collider>().isTrigger = true;

    private void Awake()
    {
        if (power == null) power = FindFirstObjectByType<LabPower>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (done || clip == null) return;
        var who = other.GetComponentInParent<ControllableCharacter>();
        if (who == null) return;
        if (onlyInBlackout && power != null && power.IsActive) return;
        done = true;

        Vector3 at;
        if (behindPlayer)
        {
            Vector3 back = -who.transform.forward;
            back.y = 0f;
            if (back.sqrMagnitude < 0.01f) back = Vector3.back;
            at = who.transform.position + back.normalized * behindDistance + Vector3.up;
        }
        else at = soundPoint != null ? soundPoint.position : transform.position;

        SfxPlayer.PlayAt(clip, at, volume, pitch, 40f, echo: true);
    }
}
