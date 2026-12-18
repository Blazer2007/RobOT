using UnityEngine;

/// <summary>
/// Habilidade "gancho": mantém o clique para prender o IGrappleTarget que está na mira.
/// A regra do peso (GrappleRule) decide quem se move: alvo mais pesado que tu -> és puxado até lá;
/// alvo mais leve ou igual -> vem ter contigo. Ao chegar, fica preso/pendurado até largares o clique.
/// Configuração em ModuleData: Range (alcance), Force (velocidade da puxada, m/s), Cooldown.
/// Acrescentar o gancho não alterou o braço, o propulsor nem o ModuleController (OCP).
/// </summary>
public class GrapplingHook : MonoBehaviour, IRobotAbility, ITargetFeedback, ITutorialProbe
{
    [SerializeField] private LayerMask aimLayers = ~0;
    [SerializeField] private float rayLength = 50f;                    // tem de cobrir câmara -> alvo
    [SerializeField][Min(0.1f)] private float stopDistance = 1.5f;     // distância a que se considera "chegou"
    [SerializeField][Min(0.5f)] private float maxPullTime = 5f;        // se não chegar a tempo, larga
    [SerializeField] private bool keepMomentum = true;                 // ao largar, a personagem mantém a velocidade
    [SerializeField][Min(0.1f)] private float maxMomentumTime = 2f;    // tempo máximo a manter essa velocidade
    [SerializeField][Min(0f)] private float boxReleaseMaxSpeed = 8f;   // velocidade máxima com que se larga uma caixa

    private readonly RaycastHit[] hits = new RaycastHit[16];
    private readonly RigidbodyPuller puller = new RigidbodyPuller();

    private ModuleData data;
    private IGrappleTarget target;
    private Rigidbody userBody;
    private GrappleOutcome outcome;
    private float pullStartTime;
    private bool arrived;
    private float nextUseTime;

    public void Setup(ModuleData moduleData) => data = moduleData;

    public bool CanUse(AbilityContext ctx) =>
        data != null && Time.time >= nextUseTime && Evaluate(ctx, out _);

    // Para a mira do ecrã
    public AbilityTargetState GetTargetState(AbilityContext ctx)
    {
        if (data == null) return AbilityTargetState.None;
        if (target != null) return AbilityTargetState.Active;
        return Evaluate(ctx, out _) ? AbilityTargetState.Available : AbilityTargetState.None;
    }

    // Para o tutorial (ITutorialProbe): target = há um alvo na mira (ou já preso), attached = preso, arrived = chegou
    public bool? Probe(string id, AbilityContext ctx)
    {
        switch (id)
        {
            case "target":
                AbilityTargetState state = GetTargetState(ctx);
                return state == AbilityTargetState.Available || state == AbilityTargetState.Active;
            case "attached": return target != null;
            case "arrived": return target != null && arrived;
            default: return null;
        }
    }

    public string KeyLabel(string token) => token == "use" ? KeyLabels.Of(KeyCode.Mouse0) : null;

    public void Use(AbilityContext ctx)
    {
        if (target != null || data == null) return;
        if (!Evaluate(ctx, out IGrappleTarget found)) return;

        if (!ctx.User.TryGetComponent(out Rigidbody body))
        {
            Debug.LogWarning($"{name}: {ctx.User.name} precisa de um Rigidbody.", this);
            return;
        }

        GrappleOutcome result = GrappleRule.Resolve(body.mass, found.Mass);
        Rigidbody moved = result == GrappleOutcome.PullUser ? body : found.Body;
        if (moved == null) return; // um alvo sem corpo nunca devia ter de se mover

        userBody = body;
        target = found;
        outcome = result;
        arrived = false;
        pullStartTime = Time.time;
        puller.Begin(moved);

        if (outcome == GrappleOutcome.PullTarget)
        {
            target.BeginPull();
            target.PullInterrupted += Release;
        }
    }

    public void Release()
    {
        if (target == null) return;

        // Se o alvo já foi destruído, não há nada a avisar
        bool targetAlive = !(target is Object destroyed && destroyed == null);
        if (outcome == GrappleOutcome.PullTarget && targetAlive)
        {
            target.PullInterrupted -= Release;
            target.EndPull();
        }

        puller.End(keepMomentum, maxMomentumTime, boxReleaseMaxSpeed);
        target = null;
        userBody = null;
        arrived = false;

        nextUseTime = Time.time + (data != null ? data.Cooldown : 0f);
    }

    private void OnDestroy() => Release();

    private void FixedUpdate()
    {
        if (target == null) return;

        // O alvo (ou o corpo que estava a ser puxado) desapareceu: largar
        if ((target is Object destroyed && destroyed == null) || !puller.IsActive || userBody == null)
        {
            Release();
            return;
        }

        Vector3 destination = outcome == GrappleOutcome.PullUser ? target.AttachPoint : userBody.position;
        arrived = puller.Step(destination, data.Force, stopDistance, Time.fixedDeltaTime);

        if (!arrived && Time.time - pullStartTime > maxPullTime) Release();
    }

    // O primeiro objeto atingido pelo raio (ignorando a própria personagem) decide:
    // se não for um IGrappleTarget livre e ao alcance, não há alvo (não se prende através de paredes).
    private bool Evaluate(AbilityContext ctx, out IGrappleTarget found)
    {
        found = null;

        int count = Physics.RaycastNonAlloc(ctx.AimRay, hits, rayLength, aimLayers, QueryTriggerInteraction.Ignore);
        Transform user = ctx.User.transform;

        int best = -1;
        float bestDistance = float.MaxValue;
        for (int i = 0; i < count; i++)
        {
            if (hits[i].collider.transform.IsChildOf(user)) continue;
            if (hits[i].distance < bestDistance)
            {
                best = i;
                bestDistance = hits[i].distance;
            }
        }

        if (best < 0) return false;

        RaycastHit hit = hits[best];
        IGrappleTarget candidate = hit.collider.GetComponentInParent<IGrappleTarget>();

        if (candidate == null || !candidate.CanBeGrappled) return false;
        if (Vector3.Distance(user.position, hit.point) > data.Range) return false;

        found = candidate;
        return true;
    }
}