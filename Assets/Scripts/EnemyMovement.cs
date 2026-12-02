using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public sealed class EnemyMovement : MonoBehaviour
{
    public enum Behaviour { Patrol, Chase, Search }

    [SerializeField] private Transform player;
    [SerializeField] private Vector3[] patrolPoints;
    [SerializeField] private LayerMask sightBlockers;
    [SerializeField] private float viewRange = 9f;
    [SerializeField, Range(5, 180)] private float halfViewAngle = 66f;
    [SerializeField] private float searchDuration = 4f;
    [SerializeField] private Renderer signal;

    private NavMeshAgent agent;
    private Rigidbody playerBody;
    private GuardCues cues;
    private int occlusionLayers;
    private const float HearingRange = 5.4f;
    private float nextHearing;
    private MaterialPropertyBlock signalProperties;
    private float viewCosine;
    private float nextSense;
    private float searchUntil;
    private Vector3 lastSeen;
    private int patrolIndex;
    private bool patrolDestinationSet;

    public Behaviour State { get; private set; }

    public void Configure(Transform target) => player = target;

    public void ConfigurePatrol(Vector3[] points, LayerMask blockers, Renderer indicator)
    {
        patrolPoints = points;
        sightBlockers = blockers;
        signal = indicator;
    }

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        viewCosine = Mathf.Cos(halfViewAngle * Mathf.Deg2Rad);
        signalProperties = new MaterialPropertyBlock();
        playerBody = player != null ? player.GetComponent<Rigidbody>() : null;
        occlusionLayers = sightBlockers.value | LayerMask.GetMask("ArenaGround");
        if (signal != null)
        {
            cues = gameObject.AddComponent<GuardCues>();
            cues.Configure(viewRange, halfViewAngle, HearingRange, signal.sharedMaterial);
        }
        ApplyState(Behaviour.Patrol);
    }

    // The scene's NavMeshSurface registers its baked data in OnEnable.
    private void Start() => agent.enabled = true;

    public void StopMovement()
    {
        if (agent.isOnNavMesh)
            agent.isStopped = true;
        cues?.Hide();
        enabled = false;
    }

    private void Update()
    {
        if (!agent.isOnNavMesh || Time.time < nextSense)
            return;

        nextSense = Time.time + .12f;
        if (player == null)
        {
            if (agent.hasPath)
                agent.ResetPath();
            return;
        }

        if (CanSeePlayer())
        {
            lastSeen = player.position;
            if (State != Behaviour.Chase)
                ApplyState(Behaviour.Chase);
            SetDestination(lastSeen);
            return;
        }

        if (CanHearPlayer())
        {
            nextHearing = Time.time + .8f;
            if (State != Behaviour.Search)
                ApplyState(Behaviour.Search);
            searchUntil = Time.time + searchDuration;
            if (!SetDestination(player.position))
                agent.ResetPath();
            cues?.HeardNoise();
            return;
        }

        if (State == Behaviour.Chase)
        {
            ApplyState(Behaviour.Search);
            searchUntil = Time.time + searchDuration;
            if (!SetDestination(lastSeen))
                agent.ResetPath();
            return;
        }

        if (State == Behaviour.Search)
        {
            if (Time.time < searchUntil)
            {
                if (Arrived())
                    transform.Rotate(0f, 16f, 0f);
                return;
            }

            ApplyState(Behaviour.Patrol);
            patrolDestinationSet = false;
        }

        if (patrolPoints == null || patrolPoints.Length == 0)
            return;

        if (!patrolDestinationSet || Arrived())
        {
            patrolDestinationSet = SetDestination(patrolPoints[patrolIndex]);
            patrolIndex = (patrolIndex + 1) % patrolPoints.Length;
        }
    }

    public bool HasClearSight(Vector3 target)
    {
        Vector3 eye = transform.position + Vector3.up * .67f;
        return !Physics.Linecast(eye, target + Vector3.up * .12f, occlusionLayers, QueryTriggerInteraction.Ignore);
    }

    private bool CanSeePlayer()
    {
        Vector3 offset = player.position - transform.position;
        if (offset.sqrMagnitude > viewRange * viewRange)
            return false;
        offset.y = 0;

        if (offset.sqrMagnitude > 2.25f && Vector3.Dot(transform.forward, offset.normalized) < viewCosine)
            return false;

        return HasClearSight(player.position);
    }

    private bool CanHearPlayer()
    {
        if (playerBody == null || Time.time < nextHearing)
            return false;

        float volume = Mathf.InverseLerp(2f, 6f, playerBody.linearVelocity.magnitude);
        float range = Mathf.Lerp(1.6f, HearingRange, volume);
        if (!HasClearSight(player.position))
            range *= .65f;
        return volume > .08f && Vector3.SqrMagnitude(player.position - transform.position) < range * range;
    }

    private bool SetDestination(Vector3 position) =>
        NavMesh.SamplePosition(position, out NavMeshHit point, 1.5f, agent.areaMask) && agent.SetDestination(point.position);

    private bool Arrived() =>
        !agent.pathPending && (!agent.hasPath || agent.remainingDistance <= agent.stoppingDistance + .25f);

    private void ApplyState(Behaviour state)
    {
        State = state;
        cues?.SetState(state);
        agent.speed = state switch { Behaviour.Chase => 3.15f, Behaviour.Search => 2.45f, _ => 1.8f };
        if (signal == null)
            return;

        Color tint = state switch
        {
            Behaviour.Chase => GuardCues.ChaseTint,
            Behaviour.Search => GuardCues.SearchTint,
            _ => new Color32(180, 249, 222, 255)
        };
        signalProperties.SetColor("_BaseColor", tint);
        signalProperties.SetColor("_EmissionColor", tint * 1.55f);
        signal.SetPropertyBlock(signalProperties);
    }
}
