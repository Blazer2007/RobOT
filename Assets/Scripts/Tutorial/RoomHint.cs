using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Pista de uma sala do tutorial: mostra no painel do tutorial (o mesmo dos módulos) frases que apontam
/// para o problema sem dar a solução. Aparece enquanto a personagem controlada está dentro deste trigger.
/// Cada frase passa sozinha: quando a sua ação acontece (alavanca, placa, terminal...), quando o jogador carrega na
/// tecla pedida ou se mexe (frases de controlos), ou, se não tiver nada disso, depois de a barra encher (tempo de leitura). Enter salta. Depois da última só volta a aparecer com H (rever).
/// Pôr no objeto da sala que já tem o trigger (ex.: o RoomTrigger).
/// </summary>
[RequireComponent(typeof(Collider))]
public class RoomHint : MonoBehaviour
{
    [Serializable]
    private struct Step
    {
        [TextArea(2, 4)] public string text;
        [Tooltip("IActivationSource (alavanca, placa, terminal...). A frase passa quando isto ligar. Vazio = passa com o tempo de leitura.")]
        public MonoBehaviour doneWhen;
        [Tooltip("Frase de controlo: passa quando esta tecla é carregada com a frase no ecrã. None = não usa.")]
        public KeyCode doneWhenPressed;
        [Tooltip("Frase de controlo: passa quando o jogador anda (WASD / setas).")]
        public bool doneWhenMoving;
    }

    [SerializeField] private string title = "Sala";
    [SerializeField] private Step[] steps;
    [SerializeField, Min(0.5f)] private float readSeconds = 6f;
    [SerializeField] private KeyCode skipKey = KeyCode.Return;
    [SerializeField] private KeyCode reviewKey = KeyCode.H;

    private readonly HashSet<ControllableCharacter> inside = new HashSet<ControllableCharacter>();
    private ITutorialView view;
    private CharacterSwitcher switcher;
    private IActivationSource[] sources;
    private bool[] done; // uma ação que já aconteceu conta, mesmo que depois desligue (ex.: sair da placa)
    private int index;
    private float read;
    private bool visible;

    private void Awake()
    {
        view = FindFirstObjectByType<ModuleTutorialPanel>();
        switcher = FindFirstObjectByType<CharacterSwitcher>();
        steps ??= new Step[0];
        sources = new IActivationSource[steps.Length];
        done = new bool[steps.Length];
        for (int i = 0; i < steps.Length; i++) sources[i] = InterfaceResolver.ResolveOne<IActivationSource>(steps[i].doneWhen);
    }

    private void OnTriggerEnter(Collider other)
    {
        var character = other.GetComponentInParent<ControllableCharacter>();
        if (character != null) inside.Add(character);
    }

    private void OnTriggerExit(Collider other)
    {
        var character = other.GetComponentInParent<ControllableCharacter>();
        if (character != null) inside.Remove(character);
    }

    private void Update()
    {
        if (view == null || Time.timeScale == 0f) return;

        bool here = switcher != null && switcher.Current != null && inside.Contains(switcher.Current);
        if (here && Input.GetKeyDown(reviewKey)) // rever: recomeça (ações que continuam ligadas contam logo outra vez)
        {
            Array.Clear(done, 0, done.Length);
            index = 0;
            visible = false;
        }

        // Ações feitas fora de ordem também contam
        for (int i = 0; i < steps.Length; i++)
            if (sources[i] != null && sources[i].IsActive) done[i] = true;

        int before = index;
        while (index < steps.Length && done[index]) index++;

        bool shouldShow = index < steps.Length && here;
        if (shouldShow != visible || (shouldShow && index != before))
        {
            visible = shouldShow;
            read = 0f;
            if (visible) view.Show(title, steps[index].text, index, steps.Length); else view.Hide();
        }
        if (!visible) return;

        if (Input.GetKeyDown(skipKey)) { index = steps.Length; visible = false; view.Hide(); return; }

        Step step = steps[index];
        bool moved = Input.GetAxisRaw("Horizontal") != 0f || Input.GetAxisRaw("Vertical") != 0f;
        if ((step.doneWhenPressed != KeyCode.None && Input.GetKeyDown(step.doneWhenPressed)) || (step.doneWhenMoving && moved))
            done[index] = true;
        else if (sources[index] == null && step.doneWhenPressed == KeyCode.None && !step.doneWhenMoving) // sem ação: passa quando a barra encher
        {
            read += Time.deltaTime;
            view.SetHoldProgress(read / readSeconds);
            if (read >= readSeconds) done[index] = true;
        }
    }
}
