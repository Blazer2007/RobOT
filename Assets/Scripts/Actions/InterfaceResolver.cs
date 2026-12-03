using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// O Unity não mostra campos do tipo interface no Inspector, por isso arrastam-se MonoBehaviours
/// e procura-se a interface neles. Este auxiliar faz essa procura (e avisa se algo estiver mal)
/// num só sítio, como o RequirementGroupFactory faz para os requisitos.
/// </summary>
public static class InterfaceResolver
{
    public static T[] Resolve<T>(MonoBehaviour[] sources, UnityEngine.Object context) where T : class
    {
        var list = new List<T>();

        if (sources != null)
        {
            foreach (MonoBehaviour source in sources)
            {
                T found = ResolveOne<T>(source);
                if (found == null)
                {
                    Debug.LogError($"{context.name}: um elemento está vazio ou não implementa {typeof(T).Name}.", context);
                    continue;
                }
                list.Add(found);
            }
        }

        return list.ToArray();
    }

    // O próprio componente, ou o primeiro do mesmo GameObject que implemente T. null se não houver.
    public static T ResolveOne<T>(MonoBehaviour source) where T : class
    {
        if (source == null) return null;

        T found = source as T;
        return found ?? source.GetComponent<T>();
    }
}
