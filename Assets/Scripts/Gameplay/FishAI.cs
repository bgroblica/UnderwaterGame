using UnityEngine;
using UnityEngine.AI;
using Unity.Netcode;

[RequireComponent(typeof(NavMeshAgent))]
public class FishAi : NetworkBehaviour
{
    [Header("Waypoints")]
    [SerializeField] private Transform[] patrolPoints;

    private int targetPoint = 0;

    [Header("Fish Stats")]
    [SerializeField] private float speed = 4f;
    [SerializeField] private float speedChase = 10f;
    [SerializeField] private float rangeTarget = 0.8f;
    [SerializeField] private float fishAcceleration = 20f;

    [Header("Attack Stats")]
    [SerializeField] private float attackRange = 1f;
    [SerializeField] private float oxygenDamage = 10f;
    [SerializeField] private float timeToChasesAgain = 3f;

    private float nextAttackTime = 0f;

    public bool canChase => Time.time >= nextAttackTime;

    [Header("Rotation Settings")]
    [SerializeField] private float rotationSpeed = 360f;

    [Header("Detection Stats")]
    [SerializeField] private float detectRange = 5f;
    [SerializeField] private float loseTargetRange = 8f;
    [SerializeField] private float detectionInterval = 0.25f;

    private NavMeshAgent agent;
    private Transform targetPlayer;
    private float nextDetectionTime;

    private NetworkVariable<bool> chasingState = new(false);

    public bool isChasing{ get => chasingState.Value; private set => chasingState.Value = value;}

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();

        agent.updateRotation = false;
        agent.updateUpAxis = false;

        agent.enabled = false;
    }

    public override void OnNetworkSpawn()
    {
        agent.enabled = IsServer;

        if (!IsServer)
            return;

        agent.speed = speed;
        agent.stoppingDistance = rangeTarget;
        agent.acceleration = fishAcceleration;
    }

    public override void OnNetworkDespawn()
    {
        agent.enabled = false;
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

        if (Time.time >= nextDetectionTime)
        {
            nextDetectionTime = Time.time + detectionInterval;

            UpdateTarget();
        }

        if (isChasing && targetPlayer != null)
        {
            ChasePlayer();
        }
        else
        {
            Patrol();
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

        if (!agent.hasPath)
        {
            agent.SetDestination(patrolPoints[targetPoint].position);
            return;
        }

        if (agent.remainingDistance <= agent.stoppingDistance + 0.1f)
        {
            ChangeWaypoint();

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
            isChasing = true;
            return;
        }

        if (targetPlayer != null)
        {
            float distance = Vector2.Distance(transform.position, targetPlayer.position);

            if (distance <= loseTargetRange)
                return;
        }

        targetPlayer = null;
        isChasing = false;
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
        if (!IsServer || !canChase || targetPlayer == null)
            return;

        if (Timer.Instance == null)
            return;

        Timer.Instance.GetDamage(oxygenDamage);

        Debug.Log($"Fish attacked {targetPlayer.name} " +$"and removed {oxygenDamage} oxygen.");

        isChasing = false;
        targetPlayer = null;

        nextAttackTime = Time.time + timeToChasesAgain;

        agent.ResetPath();

        Patrol();
    }

    private void RotateFish()
    {
        Vector3 velocity = agent.velocity;

        Vector2 direction = new Vector2(
            velocity.x,
            velocity.y
        );

        if (direction.sqrMagnitude < 0.01f)
            return;

        float angle = Mathf.Atan2(
            direction.y,
            direction.x
        ) * Mathf.Rad2Deg;

        Quaternion targetRotation = Quaternion.Euler(
            0f, 0f, angle
        );

        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            targetRotation,
            rotationSpeed * Time.deltaTime
        );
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