using UnityEngine;

/// <summary>
/// Ação: liga, desliga ou alterna um conjunto de IActivatable (ventoinhas, lasers...).
/// Ex.: alavanca ativada -> desliga a ventoinha.
/// </summary>
public class SetActivatablesAction : MonoBehaviour, IAction
{
    public enum Mode { TurnOn, TurnOff, Toggle }

    [SerializeField] private Mode mode = Mode.TurnOff;
    [SerializeField] private MonoBehaviour[] targets; // IActivatable, os objetos que serão ativados/desativados.

    private IActivatable[] activatables;

    private void Awake()
    {
        activatables = InterfaceResolver.Resolve<IActivatable>(targets, this);
    }

    public void Execute(GameObject instigator)
    {
        foreach (IActivatable activatable in activatables)
        {
            switch (mode)
            {
                case Mode.TurnOn: activatable.SetOn(true); break;
                case Mode.TurnOff: activatable.SetOn(false); break;
                default: activatable.SetOn(!activatable.IsOn); break;
            }
        }
    }
}
