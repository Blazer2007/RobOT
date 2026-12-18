using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Faz brilhar o objeto que o E vai usar: acrescenta o material de realce (RobOT/InteractHighlight)
/// aos renderers do objeto em foco e tira-o quando o foco muda.
/// Ouve todos os PlayerInteractor (Rob e O.T), como o InteractionMessageUI: segue quem estás a jogar.
/// Nunca mexe nos assets dos materiais, só na lista de materiais de cada renderer.
/// Custo: o realce é um material a mais por renderer, por isso (1) tira-se SEMPRE por referência
/// (nunca restaurando uma lista antiga, que podia deixar materiais acumulados), (2) nunca se acrescenta
/// duas vezes ao mesmo renderer, (3) não se realça um objeto com renderers a mais (ex.: o fallback ao pai
/// apanhava um nível inteiro) e (4) não se criam arrays novos a cada mudança de foco.
/// Um objeto com IFocusHighlightGate pode pedir para não ser realçado (ex.: já tem outro destaque).
/// </summary>
public class InteractHighlighter : MonoBehaviour
{
    [SerializeField] private Material highlight;
    [SerializeField, Min(1)] private int maxRenderers = 16; // acima disto não realça (e avisa uma vez)

    private readonly List<(PlayerInteractor interactor, Action<IInteractable> handler)> subscriptions =
        new List<(PlayerInteractor, Action<IInteractable>)>();
    private readonly List<Renderer> lit = new List<Renderer>();
    private readonly List<Renderer> rendererBuffer = new List<Renderer>();
    private readonly List<Material> materialBuffer = new List<Material>();
    private readonly HashSet<GameObject> warned = new HashSet<GameObject>();
    private PlayerInteractor owner;
    private Component focused;         // objeto em foco (mesmo que não esteja realçado)
    private bool focusedSuppressed;     // o gate pediu para não o realçar

    private void OnEnable()
    {
        foreach (PlayerInteractor interactor in FindObjectsByType<PlayerInteractor>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            PlayerInteractor source = interactor;
            Action<IInteractable> handler = target => OnFocusChanged(source, target);
            interactor.FocusChanged += handler;
            subscriptions.Add((interactor, handler));
        }
    }

    private void OnDisable()
    {
        foreach (var (interactor, handler) in subscriptions)
            if (interactor != null) interactor.FocusChanged -= handler;
        subscriptions.Clear();
        owner = null;
        focused = null;
        Clear();
    }

    private void OnFocusChanged(PlayerInteractor source, IInteractable target)
    {
        if (target != null) owner = source;
        else if (source != owner) return; // outro interactor a perder o foco não apaga o realce de quem está a jogar
        else owner = null;

        focused = target as Component;
        Refresh();
    }

    private void Refresh()
    {
        Clear();
        focusedSuppressed = false;
        if (focused == null) return;

        IFocusHighlightGate gate = focused.GetComponentInParent<IFocusHighlightGate>();
        focusedSuppressed = gate != null && gate.SuppressFocusHighlight;
        if (!focusedSuppressed) Light(focused.gameObject);
    }

    private void Light(GameObject go)
    {
        if (highlight == null) return;

        go.GetComponentsInChildren(false, rendererBuffer);
        if (rendererBuffer.Count == 0 && go.transform.parent != null)
            go.transform.parent.GetComponentsInChildren(false, rendererBuffer);

        if (rendererBuffer.Count > maxRenderers)
        {
            if (warned.Add(go)) Debug.LogWarning($"{name}: {go.name} tem {rendererBuffer.Count} renderers (máx. {maxRenderers}): não é realçado. Põe o IInteractable no objeto da malha ou sobe o máximo.", go);
            return;
        }

        foreach (Renderer r in rendererBuffer)
        {
            if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer || !r.enabled) continue;

            r.GetSharedMaterials(materialBuffer);
            if (materialBuffer.Contains(highlight)) continue; // nunca duas vezes
            materialBuffer.Add(highlight);
            r.SetSharedMaterials(materialBuffer);
            lit.Add(r);
        }
    }

    private void Clear()
    {
        foreach (Renderer r in lit)
            if (r != null) RemoveHighlight(r); // o objeto pode já ter sido destruído (ex.: bateria apanhada)
        lit.Clear();
    }

    // Tira o realce por referência: o resto da lista de materiais fica como estiver
    private void RemoveHighlight(Renderer r)
    {
        r.GetSharedMaterials(materialBuffer);
        if (materialBuffer.RemoveAll(m => m == highlight) > 0) r.SetSharedMaterials(materialBuffer);
    }

    private void LateUpdate()
    {
        // O objeto em foco pode desaparecer sem o foco mudar no mesmo frame: limpa o que já não existe
        for (int i = lit.Count - 1; i >= 0; i--)
            if (lit[i] == null || !lit[i].gameObject.activeInHierarchy)
            {
                if (lit[i] != null) RemoveHighlight(lit[i]);
                lit.RemoveAt(i);
            }

        // O gate pode mudar com o objeto já em foco (ex.: o destaque foi dispensado ao interagir)
        if (focused != null)
        {
            IFocusHighlightGate gate = focused.GetComponentInParent<IFocusHighlightGate>();
            if ((gate != null && gate.SuppressFocusHighlight) != focusedSuppressed) Refresh();
        }
    }
}