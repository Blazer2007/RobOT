using System;
using UnityEngine;

[RequireComponent(typeof(Camera))]
public class HybridCameraController : MonoBehaviour, ICameraView
{
    [SerializeField] private Transform target; // Jogador
    [SerializeField] private Vector3 headOffset = new Vector3(0f, 1.6f, 0f); // Offset(altura) da cabeça do jogador
    [SerializeField] private float thirdPersonDistance = 4f; // Quão longe a camera fica do jogador
    [SerializeField] private float collisionRadius = 0.25f; // raio de colisão da camera(com paredes)
    [SerializeField] private LayerMask obstructionLayers = ~0; // todas as layers obstruem a camara

    // Escolhe no Inspector quais layers esconder em 1ª pessoa
    [SerializeField] private LayerMask hideInFirstPerson;
    [SerializeField] private CharacterSwitcher characterSwitcher; // Referência ao CharacterSwitcher para saber qual personagem está ativa

    [SerializeField] private float mouseSensitivity = 2f;
    [SerializeField] private float minPitch = -80f;
    [SerializeField] private float maxPitch = 80f;
    [SerializeField] private KeyCode toggleKey = KeyCode.V; // Tecla que permite trocar a camara(entre 1ª e 3ª pessoa)

    private Camera cam; // Referência à câmara
    private float yaw; // Angulo horizontal da camara
    private float pitch; // Angulo vertical da camara

    private bool isThisRob => characterSwitcher.Current != null && characterSwitcher.Current.CompareTag("Rob"); // Verifica se a personagem ativa é o Rob
    public bool IsFirstPerson { get; private set; }
    public event Action<bool> ViewModeChanged;

    public Quaternion PlanarRotation => Quaternion.Euler(0f, yaw, 0f);
    public bool AlignsCharacterToView => IsFirstPerson;

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
        UpdateLayerVisibility();
    }

    // NOVO: Guarda a referência da câmara e garante o estado inicial correto
    private void Awake()
    {
        cam = GetComponent<Camera>();
        UpdateLayerVisibility();
    }

    private void OnEnable()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void OnDisable()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void LateUpdate()
    {
        if (Time.timeScale == 0f) return;
        if (target == null) return;

        if (Input.GetKeyDown(toggleKey))
        {
            IsFirstPerson = !IsFirstPerson;
            UpdateLayerVisibility(); // Atualiza a visibilidade ao trocar de vista
            ViewModeChanged?.Invoke(IsFirstPerson);
        }

        yaw += Input.GetAxis("Mouse X") * mouseSensitivity;
        pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * mouseSensitivity, minPitch, maxPitch);

        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 head = target.position + headOffset;

        if (IsFirstPerson)
        {
            transform.SetPositionAndRotation(head, rotation);
            return;
        }

        Vector3 direction = rotation * Vector3.back;
        float distance = thirdPersonDistance;
        if (Physics.SphereCast(head, collisionRadius, direction, out RaycastHit hit,
                thirdPersonDistance, obstructionLayers, QueryTriggerInteraction.Ignore))
            distance = hit.distance;

        transform.SetPositionAndRotation(head + direction * distance, rotation);
    }

    // Liga ou desliga as layer na Culling Mask da câmara
    private void UpdateLayerVisibility()
    {
        if (cam == null) cam = GetComponent<Camera>();
        if (IsFirstPerson && isThisRob)
            cam.cullingMask &= ~hideInFirstPerson; // Esconde em 1ª pessoa
        else
            cam.cullingMask |= hideInFirstPerson;  // Mostra em 3ª pessoa
    }
}