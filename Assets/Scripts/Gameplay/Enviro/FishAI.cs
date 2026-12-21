using UnityEngine;
using UnityEngine.AI;
using Unity.Netcode;

[RequireComponent(typeof(NavMeshAgent))]
public class FishAi : NetworkBehaviour
{
    public enum FishState
    {
        Patrolling,
        Chasing,
        Attacking,
        Fleeing
    }

    [Header("Waypoints")]
    [SerializeField] private Transform[] patrolPoints;

    private int targetPoint = 0;

    [Header("Fish Stats")]
    [SerializeField] private float speed = 4f;
    [SerializeField] private float speedChase = 10f;
    [SerializeField] private float rangeTarget = 0.8f;
    [SerializeField] private float fishNormalAcceleration = 20f;
    [SerializeField] private float rotationNormalSpeed = 360f;

    [Header("Attack Stats")]
    [SerializeField] private float attackRange = 1f;
    [SerializeField] private float oxygenDamage = 10f;
    [SerializeField] private float timeToChasesAgain = 3f;

    [SerializeField] private float lungeSpeed = 16f;
    [SerializeField] private float lungeAcceleration = 60f;
    [SerializeField] private float biteHitRange = 1.2f;
    [SerializeField] private float attackTimeout = 1.5f;

    private float nextAttackTime = 0f;

    private float rotationSpeed;

    private float fishAcceleration;

    public bool canChase => !isFleeing && Time.time >= nextAttackTime && Time.time >= fleeEndTime;

    [Header("Detection Stats")]
    [SerializeField] private float detectRange = 5f;
    [SerializeField] private float loseTargetRange = 8f;
    [SerializeField] private float detectionInterval = 0.25f;

    [Header("Fleeing Stats")]
    [SerializeField] private float speedFlee = 12f;
    [SerializeField] private float fishFleeAcceleration = 35f;
    [SerializeField] private float fleeDuration = 5f;
    [SerializeField] private float rotationFleeSpeed = 480f;

    [Header("Animation")]
    [SerializeField] private Animator animator;

    [SerializeField, Min(0f)]
    private float patrolAnimationSpeed = 1f;

    [SerializeField, Min(0f)]
    private float chaseAnimationSpeed = 1.5f;

    [SerializeField, Min(0f)]
    private float fleeAnimationSpeed = 2f;

    private static readonly int SwimSpeedHash = Animator.StringToHash("SwimSpeed");

    private static readonly int BiteHash = Animator.StringToHash("Bite");

    private float fleeEndTime;

    private NavMeshAgent agent;
    private Transform targetPlayer;
    private float nextDetectionTime;

    private NetworkVariable<FishState> fishState = new NetworkVariable<FishState>(FishState.Patrolling, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    public FishState State => fishState.Value;

    public bool isChasing => State == FishState.Chasing;
    public bool isFleeing => State == FishState.Fleeing;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();

        agent.updateRotation = false;
        agent.updateUpAxis = false;

        agent.enabled = false;

        rotationSpeed = rotationNormalSpeed;
        fishAcceleration = fishNormalAcceleration;
    }

    public override void OnNetworkSpawn()
    {
        fishState.OnValueChanged += OnFishStateChanged;

        UpdateAnimationSpeed(State);

        agent.enabled = IsServer;

        if (!IsServer)
            return;

        agent.speed = speed;
        agent.stoppingDistance = rangeTarget;
        agent.acceleration = fishAcceleration;
    }

    public override void OnNetworkDespawn()
    {
        fishState.OnValueChanged -= OnFishStateChanged;

        agent.enabled = false;
    }

    private void OnFishStateChanged(FishState previous, FishState current)
    {
        UpdateAnimationSpeed(current);
    }

    private void UpdateAnimationSpeed(FishState state)
    {
        if (animator == null)
            return;

        float animationSpeed = patrolAnimationSpeed;

        switch (state)
        {
            case FishState.Patrolling:
                animationSpeed = patrolAnimationSpeed;
                break;

            case FishState.Chasing:
                animationSpeed = chaseAnimationSpeed;
                break;

            case FishState.Fleeing:
                animationSpeed = fleeAnimationSpeed;
                break;
        }

        animator.SetFloat(SwimSpeedHash, animationSpeed);
    }

    private void Update()
    {
        if (!IsSpawned || !IsServer)
            return;

        if (!agent.isOnNavMesh)
            return;

        if (GameManager.Instance == null || !GameManager.Instance.IsPlaying)
        {
            if (agent.hasPath || agent.pathPending)
                agent.ResetPath();

            return;
        }

        if (isFleeing)
        {
            Flee();

            RotateFish();

            return;
        }

        if (Time.time >= nextDetectionTime)
        {
            nextDetectionTime = Time.time + detectionInterval;

            UpdateTarget();
        }

        switch (State)
        {
            case FishState.Chasing:

                if (targetPlayer != null)
                {
                    ChasePlayer();
                }
                else
                {
                    fishState.Value = FishState.Patrolling;

                    agent.ResetPath();

                    Patrol();
                }

                break;

            case FishState.Patrolling:

                Patrol();

                break;
        }

        RotateFish();
    }

    private void Patrol()
    {
        agent.speed = speed;

        if (patrolPoints == null || patrolPoints.Length == 0)
        {
            agent.ResetPath();
            return;
        }

        if (agent.pathPending)
            return;

        float distance = Vector2.Distance(transform.position, patrolPoints[targetPoint].position);

        if (distance <= agent.stoppingDistance + 0.1f)
        {
            ChangeWaypoint();

            agent.SetDestination(patrolPoints[targetPoint].position);

            return;
        }

        if (!agent.hasPath)
        {
            agent.SetDestination(patrolPoints[targetPoint].position);
        }
    }

    private void ChangeWaypoint()
    {
        targetPoint++;

        if (targetPoint >= patrolPoints.Length)
        {
            targetPoint = 0;
        }
    }

    private void UpdateTarget()
    {
        if (!canChase)
            return;

        Transform closestPlayer = FindClosestPlayer();

        if (closestPlayer != null)
        {
            targetPlayer = closestPlayer;

            fishState.Value = FishState.Chasing;

            return;
        }

        if (targetPlayer != null)
        {
            float distance = Vector2.Distance(transform.position, targetPlayer.position);

            if (distance <= loseTargetRange)
                return;
        }

        targetPlayer = null;

        if (isChasing)
        {
            fishState.Value = FishState.Patrolling;

            agent.ResetPath();
        }
    }

    private Transform FindClosestPlayer()
    {
        Transform closestPlayer = null;
        float closestDistance = detectRange;

        foreach (var client in NetworkManager.ConnectedClientsList)
        {
            if (client.PlayerObject == null)
                continue;

            Transform player = client.PlayerObject.transform;

            float distance = Vector2.Distance(transform.position, player.position);

            if (distance <= closestDistance)
            {
                closestDistance = distance;
                closestPlayer = player;
            }
        }

        return closestPlayer;
    }

    private void ChasePlayer()
    {
        agent.speed = speedChase;

        float distance = Vector2.Distance(transform.position, targetPlayer.position);

        if (distance <= attackRange)
        {
            TryAttacking();
            return;
        }

        agent.SetDestination(targetPlayer.position);
    }

    private void TryAttacking()
    {
        if (!IsServer || !canChase || !isChasing || targetPlayer == null)
            return;

        if (GameManager.Instance == null || !GameManager.Instance.IsPlaying)
            return;

        if (Timer.Instance == null)
            return;

        PlayBiteRpc();

        PlayerMovement movement = targetPlayer.GetComponent<PlayerMovement>();

        if (movement != null)
        {
            movement.ApplyFishHit(transform.position);
        }

        Timer.Instance.GetDamage(oxygenDamage);

        Debug.Log($"Fish attacked {targetPlayer.name} " + $"and removed {oxygenDamage} oxygen.");

        fishState.Value = FishState.Patrolling;

        targetPlayer = null;

        nextAttackTime = Time.time + timeToChasesAgain;

        agent.ResetPath();

        if (GameManager.Instance != null && GameManager.Instance.IsPlaying)
        {
            Patrol();
        }
    }

    [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)]
    private void PlayBiteRpc()
    {
        if (animator == null)
            return;

        animator.SetTrigger(BiteHash);
    }

    public void Scare(Vector3 attackerPosition)
    {
        if (!IsSpawned || !IsServer)
            return;

        if (!agent.isOnNavMesh)
            return;

        if (GameManager.Instance == null || !GameManager.Instance.IsPlaying)
            return;

        targetPlayer = null;

        fishState.Value = FishState.Fleeing;

        fleeEndTime = Time.time + fleeDuration;

        agent.ResetPath();

        agent.speed = speedFlee;

        rotationSpeed = rotationFleeSpeed;

        fishAcceleration = fishFleeAcceleration;

        agent.acceleration = fishAcceleration;

        FindEscapeWaypoint(attackerPosition);

        Debug.Log($"{name} is fleeing!");
    }

    private void FindEscapeWaypoint(Vector3 attackerPosition)
    {
        if (patrolPoints == null || patrolPoints.Length == 0)
            return;

        float furthestDistance = -1f;
        int escapePoint = -1;

        NavMeshPath path = new NavMeshPath();
        NavMeshPath bestPath = new NavMeshPath();

        for (int i = 0; i < patrolPoints.Length; i++)
        {
            Transform waypoint = patrolPoints[i];

            if (waypoint == null)
                continue;

            float distance = Vector2.Distance(attackerPosition, waypoint.position);

            if (distance <= furthestDistance)
                continue;

            if (!agent.CalculatePath(waypoint.position, path))
                continue;

            if (path.status != NavMeshPathStatus.PathComplete)
                continue;

            furthestDistance = distance;
            escapePoint = i;

            NavMeshPath temporaryPath = bestPath;
            bestPath = path;
            path = temporaryPath;
        }

        if (escapePoint == -1)
            return;

        targetPoint = escapePoint;

        agent.SetPath(bestPath);
    }

    private void Flee()
    {
        bool reachedDestination = false;

        if (patrolPoints != null && patrolPoints.Length > 0 && patrolPoints[targetPoint] != null)
        {
            float distance = Vector2.Distance(transform.position, patrolPoints[targetPoint].position);

            reachedDestination = distance <= agent.stoppingDistance + 0.1f;
        }

        if (!reachedDestination && Time.time < fleeEndTime)
            return;

        fishState.Value = FishState.Patrolling;

        agent.speed = speed;

        rotationSpeed = rotationNormalSpeed;

        fishAcceleration = fishNormalAcceleration;

        agent.acceleration = fishAcceleration;

        agent.ResetPath();

        if (reachedDestination)
            ChangeWaypoint();

        nextDetectionTime = Time.time + detectionInterval;

        Patrol();

        Debug.Log($"{name} stopped fleeing.");
    }

    private void RotateFish()
    {
        Vector3 velocity = agent.velocity;

        Vector2 direction = new Vector2(velocity.x, velocity.y);

        if (direction.sqrMagnitude < 0.01f)
            return;

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        Quaternion targetRotation = Quaternion.Euler(0f, 0f, angle);

        transform.rotation = Quaternion.RotateTowards( transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectRange);

        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, loseTargetRange);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}