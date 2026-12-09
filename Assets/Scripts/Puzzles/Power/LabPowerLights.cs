using System.Collections;
using UnityEngine;

/// <summary>
/// Luzes do laboratório: acesas com energia, apagadas sem ela.
/// No apagão também baixa a luz ambiente da cena (senão o "escuro" fica cinzento) e repõe-na ao religar.
/// Flicker(): pisca durante uns segundos e volta ao estado da energia (o aviso antes do apagão).
/// </summary>
public class LabPowerLights : MonoBehaviour
{
    [SerializeField] private LabPower power;
    [Tooltip("Vazio = todas as Light filhas deste objeto.")]
    [SerializeField] private Light[] lights;
    [Tooltip("Intensidade da luz ambiente durante o apagão (0 = preto total).")]
    [SerializeField] private float blackoutAmbient = 0.02f;
    [SerializeField] private Vector2 flickerInterval = new Vector2(0.05f, 0.25f);
    [Tooltip("Também apaga as luzes direcionais da cena (o \"sol\" que vem com a GrayMap); senão nunca fica escuro.")]
    [SerializeField] private bool includeDirectionalLights = true;

    private float normalAmbient;
    private float normalReflections;
    private Coroutine flicker;

    private void Awake()
    {
        if (lights == null || lights.Length == 0) lights = GetComponentsInChildren<Light>(true);
        if (includeDirectionalLights)
        {
            var all = new System.Collections.Generic.List<Light>(lights);
            foreach (Light l in FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (l.type == LightType.Directional && !all.Contains(l)) all.Add(l);
            lights = all.ToArray();
        }
        if (power == null) power = FindFirstObjectByType<LabPower>();
        if (power == null) Debug.LogError($"{name}: falta o LabPower.", this);
    }

    private void Start()
    {
        normalAmbient = RenderSettings.ambientIntensity;
        normalReflections = RenderSettings.reflectionIntensity;
        if (power != null) Apply(power.IsActive);
    }

    private void OnEnable()
    {
        if (power != null) power.ActivationChanged += Apply;
    }

    private void OnDisable()
    {
        if (power != null) power.ActivationChanged -= Apply;
    }

    public void Flicker(float duration)
    {
        if (flicker != null) StopCoroutine(flicker);
        flicker = StartCoroutine(FlickerRoutine(duration));
    }

    private IEnumerator FlickerRoutine(float duration)
    {
        float end = Time.time + duration;
        bool on = true;
        while (Time.time < end)
        {
            on = !on;
            SetLights(on);
            yield return new WaitForSeconds(Random.Range(flickerInterval.x, flickerInterval.y));
        }
        flicker = null;
        Apply(power == null || power.IsActive);
    }

    private void Apply(bool powered)
    {
        if (flicker != null) { StopCoroutine(flicker); flicker = null; }
        SetLights(powered);
        RenderSettings.ambientIntensity = powered ? normalAmbient : blackoutAmbient;
        RenderSettings.reflectionIntensity = powered ? normalReflections : blackoutAmbient;
        DynamicGI.UpdateEnvironment(); // a luz ambiente (modo Skybox) só muda depois disto
    }

    private void SetLights(bool on)
    {
        foreach (Light l in lights) if (l != null) l.enabled = on;
    }
}
