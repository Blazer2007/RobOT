using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Quem conta para esta trapdoor.</summary>
public enum TrapdoorTarget
{
    Any, // qualquer personagem (Rob ou O.T)
    Rob, // só o Rob
    OT   // só o O.T
}

/// <summary>
/// Deteta quantas personagens (Rob / O.T) estão dentro da área de aprisionamento.
/// Deve estar num objeto filho da trapdoor com um BoxCollider marcado como "Is Trigger".
/// Target escolhe quem conta: qualquer personagem, só o Rob ou só o O.T (feito por tag, sem referências à cena).
/// IsTrapped diz se, agora, há personagens suficientes lá dentro (para o MultiTrapdoorShutter).
/// </summary>
[RequireComponent(typeof(Collider))]
public class TrapdoorDetector : MonoBehaviour, IResetlable
{
    [SerializeField] private TrapdoorTarget target = TrapdoorTarget.Any;
    [SerializeField][Range(1, 2)] private int charactersToDetect = 1; // só para Any: quantas personagens são precisas

    // personagem -> quantos dos seus colliders estão dentro (sair de um collider não tira a personagem se outro continua dentro)
    private readonly Dictionary<GameObject, int> inside = new Dictionary<GameObject, int>();

    private int Needed => target == TrapdoorTarget.Any ? charactersToDetect : 1;

    public bool IsTrapped => inside.Count >= Needed;

    public event Action OnRequiredCharactersTrapped;
    public event Action<GameObject> OnCharacterEnterRequiredArea;
    public event Action TrappedChanged; // entrou ou saiu alguém que conta

    private void Reset()
    {
        // Garante que o collider é trigger ao adicionar o componente
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        GameObject character = GetCharacter(other);
        if (character == null) return;

        if (inside.TryGetValue(character, out int colliders))
        {
            inside[character] = colliders + 1; // outro collider da mesma personagem: já estava contada
            return;
        }

        inside[character] = 1;

        OnCharacterEnterRequiredArea?.Invoke(character);

        if (IsTrapped)
            OnRequiredCharactersTrapped?.Invoke();

        TrappedChanged?.Invoke();
    }

    private void OnTriggerExit(Collider other)
    {
        GameObject character = GetCharacter(other);
        if (character == null || !inside.TryGetValue(character, out int colliders)) return;

        if (colliders > 1)
        {
            inside[character] = colliders - 1;
            return;
        }

        inside.Remove(character);
        TrappedChanged?.Invoke();
    }

    // Devolve o objeto da personagem que conta (Rob ou OT, conforme o Target) ou null
    private GameObject GetCharacter(Collider col)
    {
        GameObject go = col.attachedRigidbody != null ? col.attachedRigidbody.gameObject : col.gameObject;

        bool isRob = go.CompareTag("Rob");
        bool isOT = go.CompareTag("OT");

        switch (target)
        {
            case TrapdoorTarget.Rob: return isRob ? go : null;
            case TrapdoorTarget.OT: return isOT ? go : null;
            default: return (isRob || isOT) ? go : null;
        }
    }

    // As personagens são teleportadas no reset, por isso o OnTriggerExit pode nunca disparar
    public void ResetState() => inside.Clear();
}