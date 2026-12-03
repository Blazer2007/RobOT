using UnityEngine;

/// <summary>
/// Roda o objeto (ex.: o Canvas do PressurePlateLabel) para ficar sempre virado para a câmara.
/// Copiar a orientação da câmara faz o texto ficar sempre direito e legível, sem espelhar.
/// Reutilizável em qualquer texto ou ícone no mundo.
/// </summary>
public class FaceCamera : MonoBehaviour
{
    [SerializeField] private bool yawOnly = true; // só roda em torno do eixo vertical (o texto não "deita")

    private Camera target;

    private void LateUpdate()
    {
        if (target == null) target = Camera.main;
        if (target == null) return;

        Vector3 forward = target.transform.forward;

        if (yawOnly)
        {
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.0001f) return; // a olhar mesmo para cima/baixo
        }

        transform.rotation = Quaternion.LookRotation(forward);
    }
}
