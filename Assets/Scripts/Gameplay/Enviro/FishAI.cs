using UnityEngine;
using System.Collections.Generic;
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
        Lunging,
        Fleeing,
        Recovering

    }

    [Header("Waypoints")]
    [SerializeField] private Transform[] patrolPoints;

    [Header("Fish Stats")]
    [SerializeField] private float speed = 4f;
    [SerializeField] private float speedChase = 10f;
    [SerializeField] private float rangeTarget = 0.8f;
    [SerializeField] private float fishNormalAcceleration = 20f;
    [SerializeField] private float rotationNormalSpeed = 360f;

    [Header("Detection Stats")]
    [SerializeField] private float detectRange = 5f;
    [SerializeField] private float loseTargetRange = 8f;
    [SerializeField] private float detectionInterval = 0.25f;

    [Header("Attack Stats")]
    [SerializeField] private float attackRange = 3f;
    [SerializeField] private float oxygenDamage = 10f;
    [SerializeField] private float timeToChasesAgain = 3f;
    [SerializeField] private float lungeSpeed = 16f;
    [SerializeField] private float lungeAcceleration = 60f;
    [SerializeField, Min(0.1f)] private float lungeDeceleration = 60f;
    [SerializeField, Min(0.1f)] private float lungeDuration = 0.4f;
    [SerializeField] private float attackTimeout = 1.5f;
    [SerializeField, Min(0.1f)] private float recoveryDuration = 0.3f;

    [Header("Attack Hitbox")]
    [SerializeField] private CapsuleCollider2D mouthHitbox;
    [SerializeField] private LayerMask playerLayer;

    [Header("Fleeing Stats")]
    [SerializeField] private float speedFlee = 12f;
    [SerializeField] private float fishFleeAcceleration = 35f;
    [SerializeField] private float fleeDuration = 5f;
    [SerializeField] private float rotationFleeSpeed = 480f;
    [SerializeField, Min(0.1f)] private float escapeSampleDistance = 5f;

    [Header("Animation")]
    [SerializeField] private Animator animator;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField, Min(0f)] private float patrolAnimationSpeed = 1f;
    [SerializeField, Min(0f)] private float chaseAnimationSpeed = 1.5f;
    [SerializeField, Min(0f)] private float fleeAnimationSpeed = 2f;

    private static readonly int SwimSpeedHash = Animator.StringToHash("SwimSpeed");
    private static readonly int SwimmingHash = Animator.StringToHash("Base Layer.Swimming");
    private static readonly int BiteHash = Animator.StringToHash("Bite");
    private static readonly int LungeHash = Animator.StringToHash("Lunge");
    private static readonly int MissHash = Animator.StringToHash("Miss");


    private NavMeshAgent agent;
    private Transform targetPlayer;


    private int targetPoint;
    private float rotationSpeed;


    private float nextDetectionTime;
    private float nextAttackTime;
    private float fleeEndTime;
    private float attackEndTime;

    private float lungeEndTime;
    private Vector2 previousMouthPosition;
    private float recoveryEndTime;

    private Vector3 lungeDirection;
    private float currentLungeSpeed;

    private readonly List<Collider2D> biteResults = new List<Collider2D>();
    private readonly List<RaycastHit2D> sweepResults = new List<RaycastHit2D>();


    private NetworkVariable<FishState> fishState = new NetworkVariable<FishState>(FishState.Patrolling, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    public FishState State => fishState.Value;

    public bool isChasing => State == FishState.Chasing;
    public bool isFleeing => State == FishState.Fleeing;
    public bool isRecovering => State == FishState.Recovering;
    public bool isAttacking => State == FishState.Attacking;
    public bool isLunging => State == FishState.Lunging;

    private bool IsAttackSequence => isAttacking || isLunging || isRecovering;

    public bool canChase => !IsAttackSequence && !isFleeing && Time.time >= nextAttackTime && Time.time >= fleeEndTime;

    private bool IsMatchPlaying => GameManager.Instance != null && GameManager.Instance.IsPlaying;
    private bool CanControlFish => IsSpawned && IsServer && agent != null && agent.enabled && agent.isOnNavMesh;

    #region Unity & Network Lifecycle

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();

        agent.updateRotation = false;
        agent.updateUpAxis = false;
        agent.enabled = false;

        rotationSpeed = rotationNormalSpeed;
    }

    public override void OnNetworkSpawn()
    {
        fishState.OnValueChanged += OnFishStateChanged;

        UpdateAnimationSpeed(State);

        agent.enabled = IsServer;

        if (!IsServer)
            return;

        ResetMovementStats();
    }

    public override void OnNetworkDespawn()
    {
        fishState.OnValueChanged -= OnFishStateChanged;

        agent.enabled = false;
    }

    private void Update()
    {
        if (!CanControlFish)
            return;

        if (!IsMatchPlaying)
        {
            if (IsAttackSequence)
                CancelAttack();

            if (agent.hasPath || agent.pathPending)
                agent.ResetPath();

            return;
        }

        if (isLunging)
        {
            UpdateLunge();
            return;
        }

        if (isAttacking)
        {
            UpdateAttack();
            return;
        }

        if (isRecovering)
        {
            UpdateRecovery();
            RotateFish();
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
            case FishState.Patrolling:
                Patrol();
                break;

            case FishState.Chasing:
                ChasePlayer();
                break;
        }

        if (!IsAttackSequence)
            RotateFish();
    }

    #endregion

    #region State Management

    private void ReturnToPatrol()
    {
        targetPlayer = null;

        ResetMovementStats();

        agent.ResetPath();

        fishState.Value = FishState.Patrolling;

        nextDetectionTime = Time.time + detectionInterval;
    }

    private void ResetMovementStats()
    {
        agent.speed = speed;
        agent.acceleration = fishNormalAcceleration;
        agent.stoppingDistance = rangeTarget;

        rotationSpeed = rotationNormalSpeed;
    }

    #endregion

    #region Detection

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

        if (isChasing)
            ReturnToPatrol();
        else
            targetPlayer = null;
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

    #endregion

    #region Patrolling

    private void Patrol()
    {
        agent.speed = speed;

        if (patrolPoints == null || patrolPoints.Length == 0)
        {
            agent.ResetPath();
            return;
        }

        if (patrolPoints[targetPoint] == null)
        {
            ChangeWaypoint();
            agent.ResetPath();
            return;
        }

        if (agent.pathPending)
            return;

        float distance = Vector2.Distance(transform.position, patrolPoints[targetPoint].position);

        if (distance <= agent.stoppingDistance + 0.1f)
        {
            ChangeWaypoint();

            if (patrolPoints[targetPoint] != null)
                agent.SetDestination(patrolPoints[targetPoint].position);

            return;
        }

        if (!agent.hasPath)
            agent.SetDestination(patrolPoints[targetPoint].position);
    }

    private void ChangeWaypoint()
    {
        targetPoint++;

        if (targetPoint >= patrolPoints.Length)
            targetPoint = 0;
    }

    #endregion

    #region Chasing

    private void ChasePlayer()
    {
        if (targetPlayer == null)
        {
            ReturnToPatrol();
            return;
        }

        agent.speed = speedChase;

        float distance = Vector2.Distance(transform.position, targetPlayer.position);

        if (distance <= attackRange)
        {
            StartAttack();
            return;
        }

        agent.SetDestination(targetPlayer.position);
    }

    #endregion

    #region Attacking

    private void StartAttack()
    {
        if (!CanControlFish || !IsMatchPlaying)
            return;

        if (!canChase || !isChasing || targetPlayer == null)
            return;

        if (Timer.Instance == null || mouthHitbox == null)
            return;

        currentLungeSpeed = 0f;
        lungeDirection = Vector3.zero;

        attackEndTime = Time.time + attackTimeout;

        agent.ResetPath();

        FacePosition(targetPlayer.position);

        fishState.Value = FishState.Lunging;

        PlayLungeRpc();
    }

    public void StartLunge()
    {
        if (!CanControlFish || !IsMatchPlaying || !isLunging)
            return;

        if (targetPlayer == null || lungeDirection != Vector3.zero)
            return;

        lungeDirection = targetPlayer.position - transform.position;
        lungeDirection.z = 0f;

        if (lungeDirection.sqrMagnitude < 0.01f)
            lungeDirection = transform.right;

        lungeDirection.Normalize();

        FacePosition(transform.position + lungeDirection);

        currentLungeSpeed = 0f;

        lungeEndTime = Time.time + lungeDuration;

        agent.stoppingDistance = 0f;

        Physics2D.SyncTransforms();

        previousMouthPosition = GetMouthPosition();
    }

    private void UpdateLunge()
    {
        if (Time.time >= attackEndTime)
        {
            MissAttack();
            return;
        }

        if (lungeDirection == Vector3.zero)
        {
            if (targetPlayer == null)
            {
                CancelAttack();
                return;
            }

            FacePosition(targetPlayer.position);
            return;
        }

        PlayerMovement hitPlayer = DetectBiteTarget();

        if (hitPlayer != null)
        {
            StartBite(hitPlayer);
            return;
        }

        if (Time.time >= lungeEndTime)
        {
            MissAttack();
            return;
        }

        currentLungeSpeed = Mathf.MoveTowards(currentLungeSpeed, lungeSpeed, lungeAcceleration * Time.deltaTime);

        agent.velocity = lungeDirection * currentLungeSpeed;
    }

    private Vector2 GetMouthPosition()
    {
        return mouthHitbox.transform.TransformPoint(mouthHitbox.offset);
    }

    private PlayerMovement DetectBiteTarget()
    {
        Physics2D.SyncTransforms();

        Vector2 mouthPosition = GetMouthPosition();

        ContactFilter2D filter = new ContactFilter2D();
        filter.SetLayerMask(playerLayer);
        filter.useTriggers = true;

        Vector2 displacement = mouthPosition - previousMouthPosition;

        if (displacement.sqrMagnitude > 0.0001f)
        {
            sweepResults.Clear();

            float radius = Mathf.Min(mouthHitbox.bounds.extents.x, mouthHitbox.bounds.extents.y);

            Physics2D.CircleCast(previousMouthPosition, radius, displacement.normalized, filter, sweepResults, displacement.magnitude);

            foreach (RaycastHit2D hit in sweepResults)
            {
                PlayerMovement player = hit.collider.GetComponentInParent<PlayerMovement>();

                if (player != null && player.IsSpawned)
                    return player;
            }
        }

        previousMouthPosition = mouthPosition;

        biteResults.Clear();

        mouthHitbox.Overlap(filter, biteResults);

        foreach (Collider2D hit in biteResults)
        {
            PlayerMovement player = hit.GetComponentInParent<PlayerMovement>();

            if (player != null && player.IsSpawned)
                return player;
        }

        return null;
    }

    private void StartBite(PlayerMovement player)
    {
        if (!CanControlFish || !IsMatchPlaying || !isLunging)
            return;

        if (player == null || Timer.Instance == null)
            return;

        fishState.Value = FishState.Attacking;

        attackEndTime = Time.time + attackTimeout;

        PlayBiteRpc();

        player.ApplyFishHit(transform.position);

        Timer.Instance.GetDamage(oxygenDamage);

        Debug.Log($"{name} bit {player.name} and removed {oxygenDamage} oxygen.");
    }

    private void UpdateAttack()
    {
        if (Time.time >= attackEndTime)
        {
            FinishAttack();
            return;
        }

        currentLungeSpeed = Mathf.MoveTowards(currentLungeSpeed, speed, lungeDeceleration * Time.deltaTime);

        agent.velocity = lungeDirection * currentLungeSpeed;
    }

    private void MissAttack()
    {
        if (!CanControlFish || !isLunging)
            return;

        Debug.Log($"{name} missed its lunge!");

        PlayMissRpc();

        BeginRecovery();
    }

    public void FinishAttack()
    {
        if (!CanControlFish || !isAttacking)
            return;

        BeginRecovery();
    }

    private void BeginRecovery()
    {
        targetPlayer = null;

        recoveryEndTime = Time.time + recoveryDuration;

        fishState.Value = FishState.Recovering;
    }

    private void CancelAttack()
    {
        if (!CanControlFish || !IsAttackSequence)
            return;

        agent.velocity = Vector3.zero;

        currentLungeSpeed = 0f;
        lungeDirection = Vector3.zero;

        nextAttackTime = Time.time + timeToChasesAgain;

        ReturnToPatrol();

        CancelBiteRpc();
    }

    #endregion

    #region Recovery
    private void UpdateRecovery()
    {
        if (lungeDirection != Vector3.zero)
        {
            currentLungeSpeed = Mathf.MoveTowards(currentLungeSpeed, speed, lungeDeceleration * Time.deltaTime);

            agent.velocity = lungeDirection * currentLungeSpeed;

            if (Time.time < recoveryEndTime || !Mathf.Approximately(currentLungeSpeed, speed))
                return;
        }

        nextAttackTime = Time.time + timeToChasesAgain;

        ResetMovementStats();

        fishState.Value = FishState.Patrolling;

        nextDetectionTime = Time.time + detectionInterval;

        lungeDirection = Vector3.zero;
        currentLungeSpeed = 0f;

        if (patrolPoints != null && patrolPoints.Length > 0 && patrolPoints[targetPoint] != null)
        {
            agent.SetDestination(patrolPoints[targetPoint].position);
        }
        else
        {
            agent.velocity = Vector3.zero;
            agent.ResetPath();
        }
    }

    #endregion

    #region Fleeing

    public void Scare(Vector3 attackerPosition)
    {
        if (!CanControlFish || !IsMatchPlaying)
            return;

        if (IsAttackSequence)
            CancelAttack();

        targetPlayer = null;

        fishState.Value = FishState.Fleeing;

        fleeEndTime = Time.time + fleeDuration;

        agent.ResetPath();

        agent.speed = speedFlee;
        agent.acceleration = fishFleeAcceleration;
        agent.stoppingDistance = rangeTarget;

        rotationSpeed = rotationFleeSpeed;

        FindEscapeWaypoint(attackerPosition);

        Debug.Log($"{name} is fleeing!");
    }

    private void Flee()
    {
        if (Time.frameCount % 30 == 0)
        {
            Debug.Log($"{name}: State={State}, HasPath={agent.hasPath}, PathPending={agent.pathPending}, PathStatus={agent.pathStatus}, Velocity={agent.velocity.magnitude}, Speed={agent.speed}, IsStopped={agent.isStopped}");
        }

        bool reachedDestination = false;

        if (patrolPoints != null && patrolPoints.Length > 0 && patrolPoints[targetPoint] != null)
        {
            float distance = Vector2.Distance(transform.position, patrolPoints[targetPoint].position);

            reachedDestination = distance <= agent.stoppingDistance + 0.1f;
        }

        if (!reachedDestination && Time.time < fleeEndTime)
            return;

        if (reachedDestination)
            ChangeWaypoint();

        ReturnToPatrol();

        Patrol();

        Debug.Log($"{name} stopped fleeing.");
    }

    private void FindEscapeWaypoint(Vector3 attackerPosition)
    {
        if (patrolPoints == null || patrolPoints.Length == 0)
            return;

        float furthestDistance = -1f;
        int escapePoint = -1;

        Vector3 escapePosition = Vector3.zero;

        NavMeshPath path = new NavMeshPath();

        NavMeshQueryFilter filter = new NavMeshQueryFilter();

        filter.agentTypeID = agent.agentTypeID;
        filter.areaMask = agent.areaMask;

        for (int i = 0; i < patrolPoints.Length; i++)
        {
            Transform waypoint = patrolPoints[i];

            if (waypoint == null)
                continue;

            if (!NavMesh.SamplePosition(waypoint.position, out NavMeshHit hit, escapeSampleDistance, filter))
            {
                Debug.LogWarning($"{name}: Waypoint {i} is not near the NavMesh.");
                continue;
            }

            float distanceFromAttacker = Vector2.Distance(attackerPosition, hit.position);
            float distanceFromFish = Vector2.Distance(transform.position, hit.position);

            if (distanceFromFish <= agent.stoppingDistance + 0.1f)
                continue;

            if (distanceFromAttacker <= furthestDistance)
                continue;

            if (!agent.CalculatePath(hit.position, path))
            {
                Debug.LogWarning($"{name}: Cannot calculate path to waypoint {i}.");
                continue;
            }

            if (path.status != NavMeshPathStatus.PathComplete)
            {
                Debug.LogWarning($"{name}: Waypoint {i} has path status {path.status}.");
                continue;
            }

            furthestDistance = distanceFromAttacker;
            escapePoint = i;
            escapePosition = hit.position;
        }

        if (escapePoint == -1)
        {
            Debug.LogWarning($"{name}: No valid escape waypoint found!");
            return;
        }

        targetPoint = escapePoint;

        bool destinationSet = agent.SetDestination(escapePosition);

        Debug.Log($"{name}: Fleeing towards waypoint {targetPoint}, DestinationSet={destinationSet}");
    }

    #endregion

    #region Movement

    private void RotateFish()
    {
        Vector3 velocity = agent.velocity;
        Vector2 direction = new Vector2(velocity.x, velocity.y);

        if (direction.sqrMagnitude < 0.01f)
            return;

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        Quaternion targetRotation = Quaternion.Euler(0f, 0f, angle);

        transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
    }

    private void FacePosition(Vector3 position)
    {
        Vector2 direction = position - transform.position;

        if (direction.sqrMagnitude < 0.01f)
            return;

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    #endregion

    #region Animation


    private void LateUpdate()
    {
        if (!IsSpawned || spriteRenderer == null)
            return;

        spriteRenderer.flipY = transform.right.x < 0f;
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

            case FishState.Attacking:
                animationSpeed = patrolAnimationSpeed;
                break;
            case FishState.Lunging:
                animationSpeed = patrolAnimationSpeed;
                break;
            case FishState.Recovering:
                animationSpeed = patrolAnimationSpeed;
                break;
        }

        animator.SetFloat(SwimSpeedHash, animationSpeed);
    }

    [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)]
    private void PlayBiteRpc()
    {
        if (animator == null)
            return;

        animator.SetTrigger(BiteHash);
    }

    [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)]
    private void CancelBiteRpc()
    {
        if (animator == null)
            return;

        animator.ResetTrigger(LungeHash);
        animator.ResetTrigger(BiteHash);
        animator.ResetTrigger(MissHash);

        animator.Play(SwimmingHash, 0, 0f);
    }

    [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)]
    private void PlayLungeRpc()
    {
        if (animator == null)
            return;

        animator.SetTrigger(LungeHash);
    }

    [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)]
    private void PlayMissRpc()
    {
        if (animator == null)
            return;

        animator.ResetTrigger(LungeHash);
        animator.ResetTrigger(BiteHash);
        animator.SetTrigger(MissHash);
    }

    #endregion

    #region Debugging

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectRange);

        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, loseTargetRange);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);

    }

    #endregion
}