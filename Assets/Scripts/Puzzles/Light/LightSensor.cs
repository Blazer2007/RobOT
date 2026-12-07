using System;
using UnityEngine;

/// <summary>
/// Sensor de luz: fica ativo enquanto uma luz (ILightEmitter, ex.: a lanterna) o ilumina.
/// É uma IActivationSource, por isso liga-se a tudo o que já existe SEM código novo:
///   - Porta: ActivationRequirement a apontar para este sensor
///   - Plataforma: MovingPlatform.activationSourceBehaviour
///   - Som: ActivationSound
///   - Revelar/esconder objetos: RevealWhenLit
/// Verifica o centro dos colliders e os cantos de cima, para objetos grandes (ex.: uma ponte)
/// não precisarem de ter a luz exatamente no meio.
/// </summary>
public class LightSensor : MonoBehaviour, IActivationSource, IResetlable
{
    [Tooltip("Depois de iluminado uma vez, fica sempre ativo (ex.: abrir uma porta para sempre).")]
    [SerializeField] private bool stayActiveOnceLit;
    [Tooltip("Segundos que a luz tem de estar em cima até ativar (0 = logo).")]
    [SerializeField] private float timeToActivate = 0f;
    [Tooltip("Segundos que continua ativo depois de a luz sair (evita piscar nas bordas do cone).")]
    [SerializeField] private float timeToDeactivate = 0.15f;
    [Tooltip("Vazio = os colliders deste objeto e dos filhos.")]
    [SerializeField] private Collider[] area;

    private float litTimer;
    private float darkTimer;
    private bool startedActive;

    public bool IsActive { get; private set; }
    public event Action<bool> ActivationChanged;

    private void Awake()
    {
        if (area == null || area.Length == 0) area = GetComponentsInChildren<Collider>(true);
        if (area.Length == 0)
            Debug.LogWarning($"{name}: LightSensor sem colliders, nunca vai detetar luz.", this);
        startedActive = IsActive;
    }

    private void FixedUpdate()
    {
        if (stayActiveOnceLit && IsActive) return;

        if (IsLitNow())
        {
            darkTimer = 0f;
            litTimer += Time.fixedDeltaTime;
            if (!IsActive && litTimer >= timeToActivate) SetActive(true);
        }
        else
        {
            litTimer = 0f;
            darkTimer += Time.fixedDeltaTime;
            if (IsActive && darkTimer >= timeToDeactivate) SetActive(false);
        }
    }

    public void ResetState()
    {
        litTimer = darkTimer = 0f;
        SetActive(startedActive);
    }

    private bool IsLitNow()
    {
        if (LightEmitters.Active.Count == 0) return false;

        foreach (Collider c in area)
        {
            if (c == null || !c.enabled) continue;
            Bounds b = c.bounds;

            if (LightEmitters.IsLit(b.center, area)) return true;

            // cantos de cima (uma lanterna aponta normalmente de cima / de lado)
            Vector3 e = b.extents * 0.9f;
            if (LightEmitters.IsLit(b.center + new Vector3( e.x, e.y,  e.z), area)) return true;
            if (LightEmitters.IsLit(b.center + new Vector3(-e.x, e.y,  e.z), area)) return true;
            if (LightEmitters.IsLit(b.center + new Vector3( e.x, e.y, -e.z), area)) return true;
            if (LightEmitters.IsLit(b.center + new Vector3(-e.x, e.y, -e.z), area)) return true;
        }
        return false;
    }

    private void SetActive(bool active)
    {
        if (active == IsActive) return;
        IsActive = active;
        ActivationChanged?.Invoke(active);
    }
}
