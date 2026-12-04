using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Parede de lasers: cria várias linhas de laser paralelas e funciona como UM só objeto
/// para o resto do jogo (composição):
/// - IActivatable: liga/desliga todas as linhas de uma vez.
/// - IActivationSource: ativa quando QUALQUER linha é atravessada (usa o LaserSensor de cada linha).
/// - IInstigatorProvider: diz que personagem atravessou.
/// Pode então ser requisito de uma porta (ActivationRequirement) ou gatilho de ações (ActivationTrigger).
/// </summary>
public class LaserWall : MonoBehaviour, IActivatable, IActivationSource, IInstigatorProvider
{
    [Header("Configuração")]
    [SerializeField] private LaserBeam laserPrefab;
    [SerializeField, Min(1)] private int lineCount = 1;
    [SerializeField] private float spacing = 0.5f;
    [SerializeField] private float laserLength = 10f;
    [SerializeField] private bool startOn = true;

    private readonly List<LaserBeam> beams = new List<LaserBeam>();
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
        foreach (LaserBeam beam in beams) beam.SetOn(on);
    }

    private void CreateLasers()
    {
        for (int i = 0; i < lineCount; i++)
        {
            LaserBeam beam = Instantiate(laserPrefab, transform);
            beam.SetLength(laserLength);

            float offset = (i - (lineCount - 1) / 2f) * spacing;
            beam.transform.localPosition = Vector3.up * offset;
            beam.transform.localRotation = Quaternion.identity;
            beam.SetOn(IsOn);

            beams.Add(beam);

            if (beam.TryGetComponent(out LaserSensor sensor))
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
}