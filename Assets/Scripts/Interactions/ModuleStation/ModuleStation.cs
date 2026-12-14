using UnityEngine;

/// <summary>
/// Estação de módulos: um ponto interagível que abre o painel para guardar e levantar módulos.
/// O armazém é partilhado (ModuleStorageHub), por isso qualquer estação do nível dá acesso ao mesmo.
/// Precisa de um Collider (o PlayerInteractor procura aqui). Funciona com o Rob e com o O.T.
/// </summary>
public class ModuleStation : MonoBehaviour, IInteractable
{
    [SerializeField] private ModuleStorageHub hub;        // vazio = procura na cena
    [SerializeField] private Transform outputPoint;       // onde cai o módulo que sai numa troca; vazio = à frente da estação
    [SerializeField] private string stationName = "Estação de módulos";
    [SerializeField][Min(0f)] private float energyPerOperation = 5f; // energia que gasta cada guardar ou levantar

    private ModuleStationPanel panel;

    public string Prompt => $"E - {stationName}";

    public bool CanInteract(GameObject interactor) => interactor.TryGetComponent<ModuleController>(out _);

    private void Awake()
    {
        if (hub == null) hub = FindFirstObjectByType<ModuleStorageHub>();
        if (hub == null) Debug.LogError($"{name}: falta um ModuleStorageHub na cena.", this);

        panel = ModuleStationPanel.GetOrCreate();
    }

    public void Interact(GameObject interactor)
    {
        if (hub == null || !interactor.TryGetComponent(out ModuleController controller)) return;

        // E com o painel aberto fecha-o
        if (panel.IsOpen)
        {
            panel.Close();
            return;
        }

        if (Time.timeScale == 0f) return; // jogo em pausa: não abre por cima do menu

        GetOutputPose(out Vector3 position, out Quaternion rotation);
        panel.Open(hub.Storage, controller, position, rotation, EnergyLocator.For(interactor), energyPerOperation);
    }

    private void GetOutputPose(out Vector3 position, out Quaternion rotation)
    {
        if (outputPoint != null)
        {
            position = outputPoint.position;
            rotation = outputPoint.rotation;
            return;
        }

        position = transform.position + transform.forward * 1.2f + Vector3.up * 0.5f;
        rotation = transform.rotation;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Vector3 at = outputPoint != null ? outputPoint.position : transform.position + transform.forward * 1.2f + Vector3.up * 0.5f;
        Gizmos.DrawWireSphere(at, 0.25f);
    }
}