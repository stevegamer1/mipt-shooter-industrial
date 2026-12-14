
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(Health))]
[RequireComponent(typeof(NavMeshAgent))]
public class Enemy : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform target;

    private Health health;
    private NavMeshAgent agent;

    public Transform Target => target;
    public Health Health => health;
    public NavMeshAgent Agent => agent;
    public bool IsDead => health.IsDead;

    private void Awake()
    {
        health = GetComponent<Health>();
        agent = GetComponent<NavMeshAgent>();
    }

    private void OnEnable()
    {
        health.Died += HandleDeath;
    }

    private void OnDisable()
    {
        health.Died -= HandleDeath;
    }

    private void HandleDeath()
    {
        agent.isStopped = true;
        agent.ResetPath();
    }


    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
    }

}
