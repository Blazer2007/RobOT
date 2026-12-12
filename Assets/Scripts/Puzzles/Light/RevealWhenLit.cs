using UnityEngine;

/// <summary>
/// Mostra (ou esconde) um objeto conforme uma fonte de ativação, normalmente um LightSensor.
/// Liga/desliga os Renderers e os Colliders "sólidos" dos alvos, por isso o objeto deixa
/// mesmo de existir para a física (ex.: uma ponte que só aguenta o Rob enquanto está iluminada).
/// - Sem "invert": aparece com luz (caminho escondido / mecanismo revelado).
/// - Com "invert": desaparece com luz (parede "fantasma" que a lanterna dissolve).
/// Os triggers não são mexidos, por isso o LightSensor pode estar no próprio objeto.
/// </summary>
public class RevealWhenLit : MonoBehaviour, IResetlable
{
    [Tooltip("Vazio = o IActivationSource deste objeto (ex.: o LightSensor ao lado).")]
    [SerializeField] private MonoBehaviour sourceBehaviour;
    [Tooltip("Vazio = este objeto.")]
    [SerializeField] private GameObject[] targets;
    [SerializeField] private bool invert;

    private IActivationSource source;

    private void Awake()
    {
        source = sourceBehaviour != null ? sourceBehaviour as IActivationSource : GetComponent<IActivationSource>();
        if (source == null) Debug.LogError($"{name}: RevealWhenLit sem IActivationSource.", this);
        if (targets == null || targets.Length == 0) targets = new[] { gameObject };
    }

    private void OnEnable()
    {
        if (source == null) return;
        source.ActivationChanged += Apply;
        Apply(source.IsActive);
    }

    private void OnDisable()
    {
        if (source != null) source.ActivationChanged -= Apply;
    }

    public void ResetState()
    {
        if (source != null) Apply(source.IsActive);
    }

    private void Apply(bool active)
    {
        bool visible = active != invert;
        foreach (GameObject target in targets)
        {
            if (target == null) continue;
            foreach (Renderer r in target.GetComponentsInChildren<Renderer>(true)) r.enabled = visible;
            foreach (Collider c in target.GetComponentsInChildren<Collider>(true))
                if (!c.isTrigger) c.enabled = visible;
        }
    }
}
