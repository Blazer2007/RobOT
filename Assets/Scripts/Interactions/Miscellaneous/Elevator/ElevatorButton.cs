using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Botão do elevador (vai no objeto do botão, onde está o collider que o PlayerInteractor deteta).
/// Só interage; quem se move é o ElevatorMover. O texto muda consoante o piso em que está.
/// </summary>
public class ElevatorButton : MonoBehaviour, IInteractable
{
    [SerializeField] private ElevatorMover elevator;
    [SerializeField] private CheckPlayerCount characterChecker; // vazio = não exige as duas personagens
    [SerializeField][FormerlySerializedAs("normalPrompt")] private string goDownPrompt = "E - Descer";
    [SerializeField] private string goUpPrompt = "E - Subir";
    [SerializeField] private string missingCharactersPrompt = "Faltam personagens";
    [SerializeField] private string blockedPrompt = "Sobrecarregado"; // o elevador tem um requisito de partida por cumprir

    private bool allInside;

    public string Prompt
    {
        get
        {
            if (!allInside) return missingCharactersPrompt;
            if (elevator != null && !elevator.TravelAllowed) return blockedPrompt;
            return elevator != null && elevator.IsAtTop ? goDownPrompt : goUpPrompt;
        }
    }

    private void Awake()
    {
        // Sem verificador, não há condição: pode-se usar sempre
        allInside = characterChecker == null;
        if (characterChecker == null)
            Debug.LogWarning($"{name}: sem CheckPlayerCount; o elevador não exige as duas personagens.", this);
    }

    private void OnEnable()
    {
        if (characterChecker != null) characterChecker.OnAllCharactersInside += OnAllCharactersInside;
    }

    private void OnDisable()
    {
        if (characterChecker != null) characterChecker.OnAllCharactersInside -= OnAllCharactersInside;
    }

    private void OnAllCharactersInside(bool allCharactersInside) => allInside = allCharactersInside;

    public bool CanInteract(GameObject interactor) => elevator != null && elevator.CanStart;

    public void Interact(GameObject interactor)
    {
        if (CanInteract(interactor) && allInside) elevator.Travel();
    }
}