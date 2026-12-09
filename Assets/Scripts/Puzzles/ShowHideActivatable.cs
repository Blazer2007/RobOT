using UnityEngine;

/// <summary>
/// IActivatable que mostra/esconde objetos (Renderers + Colliders, incluindo triggers).
/// Ex.: com um TimedActivator, um sensor de luz "pisca": escondido, a luz não o apanha e ele desativa.
/// </summary>
public class ShowHideActivatable : MonoBehaviour, IActivatable
{
    [Tooltip("Vazio = este objeto.")]
    [SerializeField] private GameObject[] targets;
    [SerializeField] private bool startOn = true;

    public bool IsOn { get; private set; }

    private void Awake()
    {
        if (targets == null || targets.Length == 0) targets = new[] { gameObject };
        IsOn = !startOn;
        SetOn(startOn);
    }

    public void SetOn(bool on)
    {
        if (on == IsOn) return;
        IsOn = on;
        foreach (GameObject target in targets)
        {
            if (target == null) continue;
            foreach (Renderer r in target.GetComponentsInChildren<Renderer>(true)) r.enabled = on;
            foreach (Collider c in target.GetComponentsInChildren<Collider>(true)) c.enabled = on;
        }
    }
}
