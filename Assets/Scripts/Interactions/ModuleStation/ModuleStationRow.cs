using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Uma linha do painel da estação: o nome do módulo e, se houver, o botão (Guardar / Levantar).
/// É o "molde" que o painel copia para cada módulo: muda o aspeto deste objeto (cores, tamanhos,
/// fonte, sprites) e todas as linhas ficam assim. Precisa de um texto, um botão e o texto do botão.
/// </summary>
public class ModuleStationRow : MonoBehaviour
{
    [SerializeField] private TMP_Text label;
    [SerializeField] private Button button;
    [SerializeField] private TMP_Text buttonLabel;

    // Usado pelo painel ao gerar a UI por código
    public void Bind(TMP_Text text, Button actionButton, TMP_Text actionLabel)
    {
        label = text;
        button = actionButton;
        buttonLabel = actionLabel;
    }

    // onClick null = linha só de informação (sem botão)
    public void Setup(string text, Color textColor, string buttonText, UnityAction onClick, bool interactable)
    {
        label.text = text;
        label.color = textColor;

        bool hasButton = onClick != null;
        button.gameObject.SetActive(hasButton);
        if (!hasButton) return;

        buttonLabel.text = buttonText;
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(onClick);
        button.interactable = interactable;
    }
}
