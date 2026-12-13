using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class RebindButton : MonoBehaviour
{
    [SerializeField] private InputActionReference actionReference;
    [SerializeField] private int bindingIndex = 0;
    [SerializeField] private TMP_Text bindingText;
    [SerializeField] private OptionsMenu settingsMenu;

    private InputActionRebindingExtensions.RebindingOperation rebindOperation;

    private void OnEnable()
    {
        UpdateText();
    }

    public void StartRebind()
    {
        InputAction action = actionReference.action;
        bindingText.text = "...";

        // a ação tem de estar desativada durante o rebind
        action.Disable();

        rebindOperation = action.PerformInteractiveRebinding(bindingIndex)
            .WithControlsExcluding("Mouse")
            .WithCancelingThrough("<Keyboard>/escape")
            .OnComplete(op =>
            {
                op.Dispose();
                action.Enable();
                UpdateText();
                settingsMenu.SaveBindings();
            })
            .OnCancel(op =>
            {
                op.Dispose();
                action.Enable();
                UpdateText();
            })
            .Start();
    }

    private void UpdateText()
    {
        InputAction action = actionReference.action;
        bindingText.text = action.GetBindingDisplayString(bindingIndex);
    }

    private void OnDestroy()
    {
        rebindOperation?.Dispose();
    }
}