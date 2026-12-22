using UnityEngine;

/// <summary>
/// Habilidade "gancho": mantém o clique esquerdo para prender o IGrappleTarget que está na mira.
/// Prender não puxa: fica uma corda com o comprimento que havia no clique (RopeMath). Com a corda esticada
/// a personagem balança; no ar o WASD dá um empurrão. Mantém a Reel Key (clique direito) para recolher a corda;
/// ao largá-la a corda fica com esse comprimento. Soltar o clique esquerdo larga o gancho.
/// A regra do peso (GrappleRule) decide quem está preso à corda: alvo mais pesado que tu -> és tu
/// (balanças); alvo mais leve ou igual -> é ele (a caixa fica pendurada de ti e vem ter contigo ao recolher).
/// Configuração em ModuleData: Range (alcance), Force (velocidade ao recolher, m/s), Cooldown.
/// Acrescentar o gancho não alterou o braço, o propulsor nem o ModuleController (OCP).
/// </summary>
[DefaultExecutionOrder(100)] // depois do PlayerMover, para a corda ter a última palavra sobre a velocidade
public class GrapplingHook : MonoBehaviour, IRobotAbility, ITargetFeedback, ITutorialProbe
{
    [SerializeField] private LayerMask aimLayers = ~0;
    [SerializeField] private float rayLength = 50f;                    // tem de cobrir câmara -> alvo
    [SerializeField][Min(0.1f)] private float stopDistance = 1.5f;     // comprimento mínimo da corda / distância a que se considera "chegou"
    [SerializeField] private KeyCode reelKey = KeyCode.Mouse1;         // mantém para recolher a corda
    [SerializeField][Min(0f)] private float swingAcceleration = 8f;    // empurrão do WASD no ar, em m/s²
    [SerializeField][Min(0f)] private float boxDamping = 4f;           // trava a caixa pendurada (por segundo)
    [SerializeField][Min(1f)] private float reelAcceleration = 30f;    // m/s² ao arrancar, ao travar e ao chegar: menor = mais suave
    [SerializeField][Min(0f)] private float releaseSpeedCap = 2f;      // velocidade horizontal máxima ao largar a meio de recolher (a vertical mantém-se)
    [SerializeField] private bool keepMomentum = true;                 // ao largar, a personagem mantém a velocidade
    [SerializeField][Min(0.1f)] private float maxMomentumTime = 2f;    // tempo máximo a manter essa velocidade
    [SerializeField][Min(0f)] private float boxReleaseMaxSpeed = 8f;   // velocidade máxima com que se larga uma caixa

    private readonly RaycastHit[] hits = new RaycastHit[16];
    private readonly RigidbodyPuller puller = new RigidbodyPuller();

    private ModuleData data;
    private IGrappleTarget target;
    private Rigidbody userBody;
    private GrappleOutcome outcome;
    private AbilityContext context;
    private IGroundedState userGrounded;
    private IMoveInput userInput;
    private float ropeLength;
    private bool reeling;
    private bool braking; // acabou de recolher e ainda está a travar até parar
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
            case "reeling": return target != null && reeling;
            default: return null;
        }
    }

    public string KeyLabel(string token)
    {
        switch (token)
        {
            case "use": return KeyLabels.Of(KeyCode.Mouse0);
            case "reel": return KeyLabels.Of(reelKey);
            default: return null;
        }
    }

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
        reeling = false;
        braking = false;
        context = ctx;
        userGrounded = ctx.User.GetComponent<IGroundedState>();
        userInput = ctx.User.GetComponent<IMoveInput>();
        puller.Begin(moved);

        if (outcome == GrappleOutcome.PullUser)
        {
            puller.SetGravity(true);          // balança como um pêndulo
            puller.SetControlLocked(false);   // no chão anda normalmente; o FixedUpdate bloqueia quando sai do chão
        }
        else
        {
            moved.linearVelocity = Vector3.zero; // a caixa fica no sítio, à distância a que estava
        }

        ropeLength = Mathf.Max(stopDistance, Vector3.Distance(moved.position, Anchor));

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

        // Largar a meio de recolher: a velocidade vertical mantém-se (para passares por cima do que estavas a agarrar);
        // a horizontal é só a da aproximação, por isso fica limitada (não te lança para a frente)
        if ((reeling || braking) && outcome == GrappleOutcome.PullUser && puller.IsActive)
        {
            Vector3 velocity = puller.Body.linearVelocity;
            Vector3 horizontal = Vector3.ClampMagnitude(new Vector3(velocity.x, 0f, velocity.z), releaseSpeedCap);
            puller.Body.linearVelocity = new Vector3(horizontal.x, velocity.y, horizontal.z);
        }

        puller.End(keepMomentum, maxMomentumTime, boxReleaseMaxSpeed);
        target = null;
        userBody = null;
        context = null;
        userGrounded = null;
        userInput = null;
        arrived = false;
        reeling = false;
        braking = false;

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

        Rigidbody moved = puller.Body;
        float deltaTime = Time.fixedDeltaTime;
        float distance = Vector3.Distance(moved.position, Anchor);

        reeling = Input.GetKey(reelKey);
        if (reeling && outcome == GrappleOutcome.PullTarget) ropeLength = RopeMath.Reel(ropeLength, distance, data.Force, stopDistance, deltaTime);

        Vector3 velocity = moved.linearVelocity;

        if (outcome == GrappleOutcome.PullUser)
        {
            // No chão e sem recolher, o PlayerMover continua a mandar; no ar (ou a recolher) manda a corda
            bool airborne = userGrounded == null || !userGrounded.IsGrounded;
            puller.SetControlLocked(airborne || reeling || braking);
            puller.SetGravity(!(reeling || braking)); // a recolher (ou a travar) não cais nem ganhas embalo

            // A corda acompanha a personagem: só tira a folga, nunca a deixa afastar-se. Quem aproxima é o Approach.
            if (reeling || braking) ropeLength = Mathf.Max(stopDistance, Mathf.Min(ropeLength, distance));

            if (reeling)
            {
                // só se aproxima, mas acelera e abranda aos poucos (reelAcceleration) em vez de dar um salto de velocidade
                Vector3 wanted = RopeMath.Approach(moved.position, Anchor, data.Force, stopDistance, reelAcceleration, deltaTime);
                velocity = Vector3.MoveTowards(velocity, wanted, reelAcceleration * deltaTime);
                braking = true;
            }
            else if (braking)
            {
                // largou a tecla: trava até parar, sem impulso (e só então volta a gravidade e o balanço)
                velocity = Vector3.MoveTowards(velocity, Vector3.zero, reelAcceleration * deltaTime);
                if (velocity.sqrMagnitude < 0.01f) braking = false;
            }
            else if (airborne) velocity += SwingPush() * (swingAcceleration * deltaTime);
        }
        else
        {
            velocity *= Mathf.Max(0f, 1f - boxDamping * deltaTime);
        }

        moved.angularVelocity = Vector3.zero;
        moved.linearVelocity = RopeMath.Constrain(moved.position, velocity, Anchor, AnchorVelocity, ropeLength, deltaTime, data.Force);
        arrived = distance <= stopDistance + 0.05f;
    }

    // Onde a corda está presa: no alvo (ficas tu preso) ou em ti (é o alvo que está preso)
    private Vector3 Anchor => outcome == GrappleOutcome.PullUser ? target.AttachPoint : userBody.position;

    private Vector3 AnchorVelocity
    {
        get
        {
            Rigidbody anchorBody = outcome == GrappleOutcome.PullUser ? target.Body : userBody;
            return anchorBody != null ? anchorBody.linearVelocity : Vector3.zero;
        }
    }

    // Direção do WASD em relação à câmara (como o PlayerMover), só no plano horizontal
    private Vector3 SwingPush()
    {
        if (userInput == null) return Vector3.zero;

        Vector2 move = userInput.Move;
        Vector3 direction = Vector3.ClampMagnitude(new Vector3(move.x, 0f, move.y), 1f);
        Quaternion yaw = context.Camera != null ? Quaternion.Euler(0f, context.Camera.transform.eulerAngles.y, 0f) : Quaternion.identity;
        return yaw * direction;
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