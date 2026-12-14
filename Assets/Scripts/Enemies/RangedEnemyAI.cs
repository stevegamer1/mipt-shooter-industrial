
using UnityEngine;
using UnityEngine.AI;

public class RangedEnemyAI : MonoBehaviour
{
    private enum State
    {
        Approach,
        Engage,
        Reposition
    }

    [Header("Combat")]
    [SerializeField] private float attackDamage = 10f;
    [SerializeField] private float attackCooldown = 1.5f;
    [SerializeField] private float shootingRange = 15f;
    [SerializeField] private float preferredDistance = 10f;
    [SerializeField] private GameObject projectilePrefab;
    [SerializeField] private Transform projectileSpawnPoint;

    [Header("Repositioning")]
    [SerializeField] private float repositionDistance = 6f;
    [SerializeField] private int positionAttempts = 12;
    [SerializeField] private float repositionInterval = 5f;

    [Header("Line of Sight")]
    [SerializeField] private Transform eyePoint;
    [SerializeField] private LayerMask obstacleMask;

    private Enemy enemy;
    private State currentState;


    private float nextAttackTime;
    private float nextRepositionTime;

    private Vector3 repositionTarget;

    private void Awake()
    {
        enemy = GetComponent<Enemy>();
    }

    private void Start()
    {
        nextRepositionTime = Time.time + repositionInterval;

        enemy.Agent.stoppingDistance = preferredDistance * 0.8f;

        currentState = State.Approach;
    }

    private void Update()
    {
        if (GameManager.Instance != null &&
            GameManager.Instance.CurrentState != GameManager.GameState.Playing)
        {
            return;
        }

        if (enemy.IsDead || enemy.Target == null)
            return;

        float distance = Vector3.Distance(
            transform.position,
            enemy.Target.position
        );

        bool canSeePlayer = HasLineOfSight();

        switch (currentState)
        {
            case State.Approach:
                UpdateApproach(distance, canSeePlayer);
                break;

            case State.Engage:
                UpdateEngage(distance, canSeePlayer);
                break;

            case State.Reposition:
                UpdateReposition();
                break;
        }
    }

    private void UpdateApproach(float distance, bool canSeePlayer)
    {
        enemy.Agent.isStopped = false;
        enemy.Agent.SetDestination(enemy.Target.position);

        if (distance <= shootingRange && canSeePlayer)
        {
            currentState = State.Engage;
        }
    }

    private void UpdateEngage(float distance, bool canSeePlayer)
    {
        enemy.Agent.isStopped = true;

        FaceTarget();

        if (!canSeePlayer)
        {
            StartRepositioning();
            return;
        }

        if (distance > shootingRange)
        {
            currentState = State.Approach;
            return;
        }

        if (Time.time >= nextRepositionTime)
        {
            StartRepositioning();
            return;
        }

        if (Time.time >= nextAttackTime)
        {
            Shoot();
            nextAttackTime = Time.time + attackCooldown;
        }
    }

    private void UpdateReposition()
    {
        enemy.Agent.isStopped = false;

        if (!enemy.Agent.pathPending &&
            enemy.Agent.remainingDistance <=
            enemy.Agent.stoppingDistance + 0.2f)
        {
            currentState = State.Approach;
            nextRepositionTime = Time.time + repositionInterval;
        }
    }

    private void Shoot()
    {
        Vector3 spawnPosition = projectileSpawnPoint != null
            ? projectileSpawnPoint.position
            : transform.position + Vector3.up;

        Vector3 targetPosition =
            enemy.Target.position;

        GameObject projectile = Instantiate(
            projectilePrefab,
            spawnPosition,
            Quaternion.identity
        );

        EnemyProjectile projectileComponent =
            projectile.GetComponent<EnemyProjectile>();

        projectileComponent.Initialize(targetPosition, transform);

        Debug.Log("Ranged enemy threw a projectile!");
    }

    private void FaceTarget()
    {
        Vector3 direction =
            enemy.Target.position - transform.position;

        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
            return;

        Quaternion targetRotation =
            Quaternion.LookRotation(direction);

        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            targetRotation,
            enemy.Agent.angularSpeed * Time.deltaTime
        );
    }

    private bool HasLineOfSight()
    {
        Vector3 origin = eyePoint.position;

        Vector3 targetPosition =
            enemy.Target.position;

        Vector3 direction = targetPosition - origin;

        if (direction.sqrMagnitude > shootingRange * shootingRange)
            return false;

        if (Physics.Raycast(
            origin,
            direction.normalized,
            out RaycastHit hit,
            direction.magnitude,
            obstacleMask,
            QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        return true;
    }

    private void StartRepositioning()
    {
        if (TryFindRepositionPosition(out repositionTarget))
        {
            currentState = State.Reposition;
            enemy.Agent.isStopped = false;
            enemy.Agent.SetDestination(repositionTarget);
        }
        else
        {
            // If no suitable position exists, try again shortly.
            nextRepositionTime = Time.time + 1f;
        }
    }

    private bool TryFindRepositionPosition(out Vector3 result)
    {
        result = transform.position;

        for (int i = 0; i < positionAttempts; i++)
        {
            Vector2 randomDirection = Random.insideUnitCircle.normalized;

            Vector3 candidate =
                enemy.Target.position +
                new Vector3(
                    randomDirection.x,
                    0f,
                    randomDirection.y
                ) * repositionDistance;

            if (!NavMesh.SamplePosition(
                candidate,
                out NavMeshHit navHit,
                3f,
                NavMesh.AllAreas))
            {
                continue;
            }

            NavMeshPath path = new NavMeshPath();

            if (!enemy.Agent.CalculatePath(navHit.position, path) ||
                path.status != NavMeshPathStatus.PathComplete)
            {
                continue;
            }

            float distance = Vector3.Distance(
                navHit.position,
                enemy.Target.position
            );

            if (distance > shootingRange ||
                distance < preferredDistance * 0.5f)
            {
                continue;
            }

            if (!HasLineOfSightFrom(navHit.position))
                continue;

            result = navHit.position;
            return true;
        }

        return false;
    }

    private bool HasLineOfSightFrom(Vector3 position)
    {
        Vector3 origin = position + Vector3.up;

        Vector3 targetPosition =
            enemy.Target.position + Vector3.up;

        Vector3 direction = targetPosition - origin;

        if (Physics.Raycast(
            origin,
            direction.normalized,
            out RaycastHit hit,
            shootingRange,
            obstacleMask,
            QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        return true;
    }
}
