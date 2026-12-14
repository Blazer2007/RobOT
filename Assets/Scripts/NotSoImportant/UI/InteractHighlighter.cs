using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Faz brilhar o objeto que o E vai usar: acrescenta o material de realce (RobOT/InteractHighlight)
/// aos renderers do objeto em foco e tira-o quando o foco muda.
/// Ouve todos os PlayerInteractor (Rob e O.T), como o InteractionMessageUI: segue quem estás a jogar.
/// Nunca mexe nos assets dos materiais, só na lista de materiais de cada renderer, e repõe-na sempre.
/// </summary>
public class InteractHighlighter : MonoBehaviour
{
    [SerializeField] private Material highlight;

    private readonly List<(PlayerInteractor interactor, Action<IInteractable> handler)> subscriptions =
        new List<(PlayerInteractor, Action<IInteractable>)>();
    private readonly List<(Renderer renderer, Material[] original)> lit = new List<(Renderer, Material[])>();
    private PlayerInteractor owner;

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
        Clear();
    }

    private void OnFocusChanged(PlayerInteractor source, IInteractable target)
    {
        if (target != null) owner = source;
        else if (source != owner) return; // outro interactor a perder o foco não apaga o realce de quem está a jogar
        else owner = null;
        Clear();
        if (target is Component c && c != null) Light(c.gameObject);
    }

    private void Light(GameObject go)
    {
        if (highlight == null) return;
        Renderer[] renderers = go.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0 && go.transform.parent != null)
            renderers = go.transform.parent.GetComponentsInChildren<Renderer>();

        foreach (Renderer r in renderers)
        {
            if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer || !r.enabled) continue;
            Material[] original = r.sharedMaterials;
            var withHighlight = new Material[original.Length + 1];
            original.CopyTo(withHighlight, 0);
            withHighlight[original.Length] = highlight;
            r.sharedMaterials = withHighlight;
            lit.Add((r, original));
        }
    }

    private void Clear()
    {
        foreach (var (r, original) in lit)
            if (r != null) r.sharedMaterials = original; // o objeto pode já ter sido destruído (ex.: bateria apanhada)
        lit.Clear();
    }

    // O objeto em foco pode desaparecer sem o foco mudar no mesmo frame: limpa o que já não existe
    private void LateUpdate()
    {
        for (int i = lit.Count - 1; i >= 0; i--)
            if (lit[i].renderer == null || !lit[i].renderer.gameObject.activeInHierarchy)
            {
                if (lit[i].renderer != null) lit[i].renderer.sharedMaterials = lit[i].original;
                lit.RemoveAt(i);
            }
    }
}
