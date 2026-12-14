using TMPro;
using UnityEngine;

/// <summary>
/// Painel no canto do ecrã: quem estás a controlar (Rob / O.T) e o estado do O.T
/// ("a seguir", "parado", "sem bateria"). Encontra o Rob e o O.T sozinho (pelo nome) e só ouve eventos.
/// Se uma das personagens não existir na cena, a linha dela fica escondida.
/// </summary>
public class CharacterStatusUI : MonoBehaviour
{
    [SerializeField] private TMP_Text robLabel;
    [SerializeField] private TMP_Text otLabel;
    [SerializeField] private Color activeColor = Color.white;
    [SerializeField] private Color inactiveColor = new Color(1f, 1f, 1f, 0.55f);

    private ControllableCharacter rob, ot;
    private FollowInput otFollow;
    private RobotPowerUp otPower;

    private void Start()
    {
        foreach (ControllableCharacter c in FindObjectsByType<ControllableCharacter>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (c.name.StartsWith("Rob")) rob = c;
            else if (c.name.StartsWith("OT") || c.name.StartsWith("O.T")) ot = c;
        }
        if (ot != null)
        {
            otFollow = ot.GetComponent<FollowInput>();
            otPower = ot.GetComponent<RobotPowerUp>();
        }

        if (rob != null) rob.ControlChanged += OnChanged;
        if (ot != null) ot.ControlChanged += OnChanged;
        if (otFollow != null) otFollow.FollowingChanged += OnChanged;
        if (otPower != null)
        {
            otPower.PoweredOn += Refresh;
            otPower.PoweredOff += Refresh;
        }
        Refresh();
    }

    private void OnDestroy()
    {
        if (rob != null) rob.ControlChanged -= OnChanged;
        if (ot != null) ot.ControlChanged -= OnChanged;
        if (otFollow != null) otFollow.FollowingChanged -= OnChanged;
        if (otPower != null)
        {
            otPower.PoweredOn -= Refresh;
            otPower.PoweredOff -= Refresh;
        }
    }

    private void OnChanged(bool _) => Refresh();

    private void Refresh()
    {
        Show(robLabel, rob, "ROB");
        Show(otLabel, ot, "O.T" + OtState());
    }

    private string OtState()
    {
        if (otPower != null && !otPower.IsPowered) return " - sem bateria";
        if (ot != null && ot.IsControlled) return ""; // a seguir/parado só interessa quando controlas o Rob
        if (otFollow != null && otFollow.IsFollowing) return " - a seguir";
        return " - parado";
    }

    private void Show(TMP_Text label, ControllableCharacter character, string text)
    {
        if (label == null) return;
        label.gameObject.SetActive(character != null);
        if (character == null) return;
        bool active = character.IsControlled;
        label.text = active ? "<b>> " + text + "</b>" : "   " + text;
        label.color = active ? activeColor : inactiveColor;
    }
}
