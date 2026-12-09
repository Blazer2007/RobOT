using System;
using UnityEngine;

public class RobotPowerUp : MonoBehaviour
{
    [SerializeField] private MonoBehaviour sourceBehaviour;
    [SerializeField] private Behaviour[] enableOnPowerUp; //Lista de componentes do O.T                                         
    public bool startPowered = false; //Indica se o O.T começa ligado ou desligado
    [SerializeField] private AudioClip poweredOnSound;  // opcional: O.T a acordar
    [SerializeField] private AudioClip poweredOffSound; // opcional: O.T a ficar sem bateria
    private IActivationSource source;

    public bool IsPowered { get => startPowered; private set => startPowered = value; }

    public event Action PoweredOn;
    public event Action PoweredOff;

    private void Awake()
    {
        // A fonte é opcional: sem ela, o O.T liga/desliga só por código (PowerOn/PowerOff, ex.: bateria, apagão)
        if (sourceBehaviour != null)
        {
            source = sourceBehaviour as IActivationSource; //Referenciar o interface do sourceBehaviour
            if (source == null)
                Debug.LogError($"{name}: a fonte atribuída não implementa IActivationSource.", this);
        }

        if (!IsPowered) SetComponents(false); // só desativa os componentes se o O.T começar desligado
    }

    private void OnEnable()
    {
        if (source != null) source.ActivationChanged += OnSourceChanged;
    }

    private void OnDisable()
    {
        if (source != null) source.ActivationChanged -= OnSourceChanged;
    }

    //Ligar o OT pela fonte (ex.: Terminal)
    private void OnSourceChanged(bool active)
    {
        if (active) PowerOn(); // se não estiver ativo não faz nada
    }

    // Liga o O.T (fonte, bateria nova...)
    public void PowerOn()
    {
        if (IsPowered) return;
        IsPowered = true; // Indica que passou a estar ligado
        SetComponents(true); // Liga os componentes do O.T
        SfxPlayer.PlayAt(poweredOnSound, transform.position);
        PoweredOn?.Invoke(); // Diz a todos os que estão à escuta que o OT está ligado
    }

    // Desliga o O.T (bateria acabou). Se estiver a ser controlado, o CharacterSwitcher passa para o Rob.
    public void PowerOff()
    {
        if (!IsPowered) return;
        IsPowered = false;
        SetComponents(false);
        SfxPlayer.PlayAt(poweredOffSound, transform.position);
        PoweredOff?.Invoke();
    }

    private void SetComponents(bool on)
    {
        if (enableOnPowerUp == null) return;
        foreach (var b in enableOnPowerUp) if (b != null) b.enabled = on;
    }
}