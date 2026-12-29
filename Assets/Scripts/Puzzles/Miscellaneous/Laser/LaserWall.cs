using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Parede de lasers: cria várias linhas de laser (LaserBeam ou RayLaserBeam, qualquer ILaserBeam)
/// paralelas e funciona como UM só objeto
/// para o resto do jogo (composição):
/// - IActivatable: liga/desliga todas as linhas de uma vez.
/// - IActivationSource: ativa quando QUALQUER linha é atravessada (usa o LaserSensor de cada linha).
/// - IInstigatorProvider: diz que personagem atravessou.
/// Pode então ser requisito de uma porta (ActivationRequirement) ou gatilho de ações (ActivationTrigger).
/// </summary>
public class LaserWall : MonoBehaviour, IActivatable, IActivationSource, IInstigatorProvider
{
    [Header("Configuração")]
    [SerializeField] private MonoBehaviour laserPrefab; // prefab de um laser (tem de ter um ILaserBeam)
    [SerializeField, Min(1)] private int lineCount = 1;
    [SerializeField] private float spacing = 0.5f;
    [SerializeField] private Vector3 spreadAxis = Vector3.up; // eixo local ao longo do qual as linhas se distribuem
    [SerializeField] private float laserLength = 10f;
    [SerializeField] private bool startOn = true;

    private readonly List<ILaserBeam> beams = new List<ILaserBeam>();
    private readonly List<LaserSensor> sensors = new List<LaserSensor>();

    public bool IsOn { get; private set; }
    public bool IsActive { get; private set; }
    public GameObject LastInstigator { get; private set; }

    public event Action<bool> ActivationChanged;

    private void Awake() => IsOn = startOn;

    private void Start() => CreateLasers();

    private void OnDestroy()
    {
        foreach (LaserSensor sensor in sensors)
            if (sensor != null) sensor.ActivationChanged -= OnSensorChanged;
    }

    public void SetOn(bool on)
    {
        IsOn = on;
        foreach (ILaserBeam beam in beams) beam.SetOn(on);
    }

    private void CreateLasers()
    {
        if (laserPrefab == null || laserPrefab.GetComponent<ILaserBeam>() == null)
        {
            Debug.LogError($"{name}: o Laser Prefab tem de ter um componente que implemente ILaserBeam (LaserBeam ou RayLaserBeam).", this);
            return;
        }

        Vector3 axis = spreadAxis.sqrMagnitude > 0.0001f ? spreadAxis.normalized : Vector3.up;

        for (int i = 0; i < lineCount; i++)
        {
            MonoBehaviour instance = Instantiate(laserPrefab, transform);
            ILaserBeam beam = instance.GetComponent<ILaserBeam>();
            beam.SetLength(laserLength);

            float offset = (i - (lineCount - 1) / 2f) * spacing;
            instance.transform.localPosition = axis * offset;
            instance.transform.localRotation = Quaternion.identity;
            beam.SetOn(IsOn);

            beams.Add(beam);

            if (instance.TryGetComponent(out LaserSensor sensor))
            {
                sensor.ActivationChanged += OnSensorChanged;
                sensors.Add(sensor);
            }
        }
    }

    private void OnSensorChanged(bool _)
    {
        bool active = false;
        GameObject who = null;

        foreach (LaserSensor sensor in sensors)
        {
            if (sensor.IsActive)
            {
                active = true;
                who = sensor.LastInstigator;
                break;
            }
        }

        if (active) LastInstigator = who;
        if (active == IsActive) return;

        IsActive = active;
        Debug.Log($"LaserWall: ActivationChanged to {active} by {who?.name ?? "none"}");
        ActivationChanged?.Invoke(active);
    }

    // Em jogo as linhas já existem e desenham os seus próprios gizmos
    private void OnDrawGizmosSelected()
    {
        if (Application.isPlaying || laserPrefab == null) return;
        if (!laserPrefab.TryGetComponent(out ILaserPreview preview)) return;

        Vector3 axis = spreadAxis.sqrMagnitude > 0.0001f ? spreadAxis.normalized : Vector3.up;

        for (int i = 0; i < lineCount; i++)
        {
            float offset = (i - (lineCount - 1) / 2f) * spacing;
            LaserGizmos.Draw(preview, transform.TransformPoint(axis * offset), transform.rotation, laserLength);
        }
    }
}