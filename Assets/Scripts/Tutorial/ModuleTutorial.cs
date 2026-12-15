using System;
using System.Collections.Generic;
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
    [SerializeField] private KeyCode skipKey = KeyCode.Return;
    [SerializeField] private KeyCode reviewKey = KeyCode.H;

    private readonly List<(ModuleController controller, Action<IModuleInfo> handler)> subscriptions = new List<(ModuleController, Action<IModuleInfo>)>();
    private readonly HashSet<ModuleData> explained = new HashSet<ModuleData>();

    private ITutorialView view;
    private TutorialProgress progress;
    private ModuleData current;
    private ModuleController owner;
    private bool visible;

    private void Awake()
    {
        view = InterfaceResolver.ResolveOne<ITutorialView>(viewBehaviour) ?? FindFirstObjectByType<ModuleTutorialPanel>();
        if (view == null) Debug.LogError($"{name}: falta um ITutorialView (ModuleTutorialPanel).", this);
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
            Begin(pickup.Data, controller);
    }

    private void Update()
    {
        if (Time.timeScale == 0f) return;

        if (progress == null)
        {
            if (Input.GetKeyDown(reviewKey)) Review();
            return;
        }

        // Só se mostra e avança enquanto a personagem que o apanhou está a ser controlada
        bool shouldShow = owner != null && owner.isActiveAndEnabled;
        if (shouldShow != visible)
        {
            visible = shouldShow;
            if (visible) ShowCurrent(); else view.Hide();
        }
        if (!visible) return;

        if (Input.GetKeyDown(skipKey)) progress.Skip();
        else
        {
            KeyCode key = progress.Current.Key;
            if (progress.Tick(Input.GetKeyDown(key), Input.GetKey(key), Time.deltaTime) && !progress.IsFinished)
                ShowCurrent();
            else view.SetHoldProgress(progress.HoldProgress);
        }

        if (progress.IsFinished)
        {
            explained.Add(current);
            End();
        }
    }

    private void Begin(ModuleData data, ModuleController controller)
    {
        if (view == null || data.TutorialSteps == null || data.TutorialSteps.Length == 0) return;

        current = data;
        owner = controller;
        progress = new TutorialProgress(data.TutorialSteps);
        visible = true;
        ShowCurrent();
    }

    // H: repete o tutorial do módulo principal selecionado da personagem controlada
    private void Review()
    {
        foreach (var subscription in subscriptions)
        {
            ModuleController controller = subscription.controller;
            if (!controller.isActiveAndEnabled) continue;
            if (controller.Inventory.SelectedMain is ModulePickup pickup) Begin(pickup.Data, controller);
            return;
        }
    }

    private void ShowCurrent() =>
        view.Show(current.ModuleName, progress.Current.Text, progress.Index, progress.Count);

    private void End()
    {
        progress = null;
        current = null;
        owner = null;
        visible = false;
        view?.Hide();
    }
}
