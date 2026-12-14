
using UnityEngine;

public class MeleeEnemyAI : MonoBehaviour
{
    [Header("Attack")]
    [SerializeField] private float attackRange = 1.5f;
    [SerializeField] private float attackDamage = 10f;
    [SerializeField] private float attackCooldown = 1f;

    private Enemy enemy;
    private IDamageable targetDamageable;

    private float nextAttackTime;

    private void Awake()
    {
        enemy = GetComponent<Enemy>();
    }

    private void Start()
    {
        if (enemy.Target != null)
        {
            targetDamageable =
                enemy.Target.GetComponentInParent<IDamageable>();
        }

        enemy.Agent.stoppingDistance = attackRange * 0.8f;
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

        if (distance > attackRange)
        {
            ChaseTarget();
        }
        else
        {
            AttackTarget();
        }
    }

    private void ChaseTarget()
    {
        enemy.Agent.isStopped = false;
        enemy.Agent.SetDestination(enemy.Target.position);
    }

    private void AttackTarget()
    {
        enemy.Agent.isStopped = true;

        // Face the player.
        Vector3 direction =
            enemy.Target.position - transform.position;

        direction.y = 0f;

        if (direction.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation =
                Quaternion.LookRotation(direction);

            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                targetRotation,
                360f * Time.deltaTime
            );
        }

        if (Time.time >= nextAttackTime)
        {
            nextAttackTime = Time.time + attackCooldown;

            if (targetDamageable != null)
            {
                targetDamageable.TakeDamage(attackDamage);
                Debug.Log("Melee enemy attacked the player!");
            }
        }
    }
}
