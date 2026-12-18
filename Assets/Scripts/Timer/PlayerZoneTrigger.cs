using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Zona (trigger) que fica ativa enquanto o Rob ou o O.T estiverem lá dentro.
/// Serve para arrancar coisas ao entrar numa sala (ex.: o timer do nível 2).
/// Ao contrário do Checkpoint, volta a ativar sempre que alguém entra de novo.
/// Só contam personagens (IControllable): caixas e outros objetos são ignorados.
/// Como o MassSensor, limpa colliders que desapareceram sem avisar (desativados ou destruídos,
/// ex.: a personagem é teleportada no respawn) para a zona não ficar ativa para sempre.
/// </summary>
[RequireComponent(typeof(Collider))]
public class PlayerZoneTrigger : MonoBehaviour, IActivationSource, ICharacterPresence
{
    // colliders de personagens que estão dentro da zona
    private readonly HashSet<Collider> inside = new HashSet<Collider>();

    public bool IsActive { get; private set; }
    public event Action<bool> ActivationChanged;

    // Esta personagem em concreto está dentro da zona?
    public bool Contains(GameObject character)
    {
        IControllable wanted = character.GetComponentInParent<IControllable>();
        foreach (Collider c in inside)
            if (c != null && ReferenceEquals(c.GetComponentInParent<IControllable>(), wanted)) return true;
        return false;
    }

    // Ao adicionar o componente, o collider passa logo a trigger
    private void Reset() => GetComponent<Collider>().isTrigger = true;

    private void OnDisable()
    {
        inside.Clear();
        Refresh();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<IControllable>() == null) return;

        inside.Add(other);
        Refresh();
    }

    private void OnTriggerExit(Collider other)
    {
        inside.Remove(other);
        Refresh();
    }

    private void FixedUpdate()
    {
        if (inside.Count == 0) return;

        inside.RemoveWhere(c => c == null || !c.enabled || !c.gameObject.activeInHierarchy);
        Refresh();
    }

    private void Refresh()
    {
        bool active = inside.Count > 0;
        if (active == IsActive) return;

        IsActive = active;
        ActivationChanged?.Invoke(active);
    }
}