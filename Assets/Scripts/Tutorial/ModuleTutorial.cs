using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

/// <summary>
/// Ensina a usar cada módulo na primeira vez que alguém o apanha. Não pára o jogo: mostra os passos do
/// ModuleData.TutorialSteps num painel e avança quando o jogador faz a ação pedida.
/// - Só aparece para quem apanhou o módulo (some enquanto essa personagem não é a controlada).
/// - Cada módulo é explicado uma só vez por sessão (as duas personagens têm os mesmos controlos).
/// - Enter salta o tutorial. H volta a mostrá-lo para o módulo principal selecionado.
/// Escuta o ModuleInventory.ModuleAcquired de cada ModuleController (subscrito em OnEnable/OnDisable):
/// não altera o inventário, o controlador nem as habilidades. Pôr num objeto da cena (ex.: o do HUD).
/// </summary>
public class ModuleTutorial : MonoBehaviour
{
    [SerializeField] private MonoBehaviour viewBehaviour;   // ITutorialView; vazio = o ModuleTutorialPanel da cena
    [Serializable]
    private struct NamedCondition
    {
        public string id;                 // o mesmo nome que se escreve em TutorialStep.ConditionId
        public MonoBehaviour source;      // IActivationSource: zona (PlayerZoneTrigger), sensor de luz, laser, alavanca...
    }

    [Header("Condições dos passos (zona, sensor...)")]
    [SerializeField] private NamedCondition[] conditions;

    [SerializeField] private KeyCode skipKey = KeyCode.Return;
    [SerializeField] private KeyCode reviewKey = KeyCode.H;

    private readonly List<(ModuleController controller, Action<IModuleInfo> handler)> subscriptions = new List<(ModuleController, Action<IModuleInfo>)>();
    private readonly HashSet<ModuleData> explained = new HashSet<ModuleData>();

    private readonly Dictionary<string, IActivationSource> conditionSources = new Dictionary<string, IActivationSource>();
    private ITutorialView view;
    private TutorialProgress progress;
    private readonly HashSet<string> warnedProbes = new HashSet<string>();
    private ModuleData current;
    private ModulePickup currentPickup;
    private ModuleController owner;
    private bool visible;

    private void Awake()
    {
        view = InterfaceResolver.ResolveOne<ITutorialView>(viewBehaviour) ?? FindFirstObjectByType<ModuleTutorialPanel>();
        if (view == null) Debug.LogError($"{name}: falta um ITutorialView (ModuleTutorialPanel).", this);

        foreach (NamedCondition condition in conditions ?? new NamedCondition[0])
        {
            IActivationSource source = InterfaceResolver.ResolveOne<IActivationSource>(condition.source);
            if (source == null) Debug.LogError($"{name}: a condição \"{condition.id}\" está vazia ou não implementa IActivationSource.", this);
            else conditionSources[condition.id] = source;
        }
    }

    private void OnEnable()
    {
        foreach (ModuleController controller in FindObjectsByType<ModuleController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            ModuleController c = controller;
            Action<IModuleInfo> handler = module => OnAcquired(c, module);
            c.Inventory.ModuleAcquired += handler;
            subscriptions.Add((c, handler));
        }
    }

    private void OnDisable()
    {
        foreach ((ModuleController controller, Action<IModuleInfo> handler) in subscriptions)
            if (controller != null) controller.Inventory.ModuleAcquired -= handler;
        subscriptions.Clear();
        End();
    }

    private void OnAcquired(ModuleController controller, IModuleInfo module)
    {
        if (module is ModulePickup pickup && !explained.Contains(pickup.Data))
            Begin(pickup, controller);
    }

    private void Update()
    {
        if (Time.timeScale == 0f) return;

        if (progress == null)
        {
            if (Input.GetKeyDown(reviewKey)) Review();
            return;
        }

        // Só se mostra e avança enquanto a personagem que o apanhou está controlada e a condição do passo se cumpre
        bool shouldShow = ShouldShow();
        if (shouldShow != visible)
        {
            visible = shouldShow;
            if (visible) ShowCurrent(); else view.Hide();
        }
        if (!visible) return;

        if (Input.GetKeyDown(skipKey)) progress.Skip();
        else
        {
            TutorialStep step = progress.Current;
            if (progress.Tick(Input.GetKeyDown(step.Key), Input.GetKey(step.Key), ProbeState(step), Time.deltaTime) && !progress.IsFinished)
            {
                visible = ShouldShow(); // o passo seguinte pode ter outra condição (outra zona)
                if (visible) ShowCurrent(); else view.Hide();
            }
            else view.SetHoldProgress(progress.HoldProgress);
        }

        if (progress.IsFinished)
        {
            explained.Add(current);
            End();
        }
    }

    private void Begin(ModulePickup pickup, ModuleController controller)
    {
        ModuleData data = pickup.Data;
        if (view == null || data.TutorialSteps == null || data.TutorialSteps.Length == 0) return;

        currentPickup = pickup;
        current = data;
        owner = controller;
        progress = new TutorialProgress(data.TutorialSteps);
        visible = ShouldShow(); // se a condição do 1.º passo ainda não se cumpre, espera
        if (visible) ShowCurrent();
    }

    private bool ShouldShow() => owner != null && owner.isActiveAndEnabled && ConditionMet(progress.Current);

    // Sem condição (ou com um nome desconhecido, já avisado no Awake) o passo aparece sempre.
    // Uma zona que saiba quem lá está só conta para a personagem que apanhou o módulo.
    private bool ConditionMet(TutorialStep step)
    {
        if (string.IsNullOrEmpty(step.ConditionId) || !conditionSources.TryGetValue(step.ConditionId, out IActivationSource source))
            return true;

        return source is ICharacterPresence presence ? presence.Contains(owner.gameObject) : source.IsActive;
    }

    // H: repete o tutorial do módulo principal selecionado da personagem controlada
    private void Review()
    {
        foreach (var subscription in subscriptions)
        {
            ModuleController controller = subscription.controller;
            if (!controller.isActiveAndEnabled) continue;
            if (controller.Inventory.SelectedMain is ModulePickup pickup) Begin(pickup, controller);
            return;
        }
    }

    // Estado da habilidade para os passos Probe / KeyWhileProbe. Nome que a habilidade não conhece = erro avisado uma vez.
    private bool ProbeState(TutorialStep step)
    {
        if (step.Completion == TutorialCompletion.Key) return false;

        bool? value = (owner.GetAbility(currentPickup) as ITutorialProbe)?.Probe(step.ProbeId, owner.Context);
        if (value == null && warnedProbes.Add($"{current.name}:{step.ProbeId}"))
            Debug.LogError($"{name}: {current.name} tem um passo com o estado \"{step.ProbeId}\" que a habilidade não conhece (ITutorialProbe).", this);
        return value ?? false;
    }

    // Troca {token} pelo nome da tecla que a habilidade usa agora (ex.: "{mode}" -> "C")
    private string Format(string text)
    {
        ITutorialProbe probe = owner.GetAbility(currentPickup) as ITutorialProbe;
        if (probe == null) return text;

        return Regex.Replace(text, @"\{(\w+)\}", match => probe.KeyLabel(match.Groups[1].Value) ?? match.Value);
    }

    private void ShowCurrent() =>
        view.Show(current.ModuleName, Format(progress.Current.Text), progress.Index, progress.Count);

    private void End()
    {
        progress = null;
        current = null;
        currentPickup = null;
        owner = null;
        visible = false;
        view?.Hide();
    }
}