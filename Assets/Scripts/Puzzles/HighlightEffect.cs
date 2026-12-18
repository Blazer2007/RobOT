using UnityEngine;

/// <summary>
/// Destaque de um objeto: o material pulsa (emissão) enquanto estiver ligado. É um IActivatable, por isso
/// liga-se com o que já existe, sem código novo: um PlayerZoneTrigger + ActivationRequirement na zona e um
/// RequirementActivator a apontar para este componente (ver passos no Inspector do projeto).
/// - Escreve só neste objeto (MaterialPropertyBlock), nunca no material partilhado, como o ChangeOutline.
/// - A cor e o nome da propriedade mudam-se aqui: "_EmissionColor" serve o URP/Lit (o material tem de ter
///   Emission ligado, com a cor a preto); com um Shader Graph teu, escreve o nome da tua propriedade de cor.
/// - Com dismissOnInteract, deixa de pulsar para sempre na primeira vez que um jogador interage com este
///   objeto (ou com um filho dele, ex.: a ModuleStation). Não volta com o reset da sala.
/// </summary>
public class HighlightEffect : MonoBehaviour, IActivatable, IFocusHighlightGate
{
    [SerializeField] private Renderer[] renderers;                        // vazio = todos os MeshRenderer deste objeto e filhos
    [SerializeField] private string colorProperty = "_EmissionColor";    // nome da propriedade de cor no shader

    [Header("Aspeto")]
    [SerializeField, ColorUsage(false, true)] private Color color = new Color(0.2f, 0.8f, 1f);
    [SerializeField, Min(0f)] private float minIntensity = 0.2f;
    [SerializeField, Min(0f)] private float maxIntensity = 2f;
    [SerializeField, Min(0.1f)] private float pulsesPerSecond = 0.8f;
    [SerializeField] private Color offColor = Color.black;               // valor quando desligado (preto = sem brilho)

    [Header("Fim do destaque")]
    [SerializeField] private bool dismissOnInteract = true;

    private int colorId;
    private MaterialPropertyBlock block;
    private bool wanted;
    private bool dismissed;
    private PlayerInteractor[] interactors;

    public bool IsOn => wanted && !dismissed;

    // Enquanto este destaque está ligado, o InteractHighlighter não acrescenta o brilho de foco por cima
    public bool SuppressFocusHighlight => IsOn;

    private void Awake()
    {
        colorId = Shader.PropertyToID(colorProperty);
        block = new MaterialPropertyBlock();
        if (renderers == null || renderers.Length == 0) renderers = GetComponentsInChildren<MeshRenderer>();
    }

    private void OnEnable()
    {
        interactors = FindObjectsByType<PlayerInteractor>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (PlayerInteractor interactor in interactors) interactor.Interacted += OnInteracted;
        Apply(offColor);
    }

    private void OnDisable()
    {
        foreach (PlayerInteractor interactor in interactors)
            if (interactor != null) interactor.Interacted -= OnInteracted;
    }

    public void SetOn(bool on)
    {
        wanted = on;
        if (!IsOn) Apply(offColor);
    }

    private void Update()
    {
        if (!IsOn) return;

        float wave = (Mathf.Sin(Time.time * pulsesPerSecond * Mathf.PI * 2f) + 1f) * 0.5f; // 0 a 1
        Apply(color * Mathf.Lerp(minIntensity, maxIntensity, wave));
    }

    private void OnInteracted(IInteractable target)
    {
        if (!dismissOnInteract || !(target is Component used) || !used.transform.IsChildOf(transform)) return;

        dismissed = true;
        Apply(offColor);
    }

    private void Apply(Color value)
    {
        foreach (Renderer renderer in renderers)
        {
            if (renderer == null) continue;
            renderer.GetPropertyBlock(block);
            block.SetColor(colorId, value);
            renderer.SetPropertyBlock(block);
        }
    }
}