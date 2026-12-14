
using UnityEngine;

public class EnemyDeathEffect : MonoBehaviour
{
    [Header("Death Effect")]
    [SerializeField] private GameObject deadEnemyPrefab;
    public Transform player { set; private get; }
    [SerializeField] private float upwardImpulse = 2f;
    [SerializeField] private float randomImpulse = 2f;
    [SerializeField] private float randomTorque = 3f;
    [SerializeField] private float lifetime = 5f;

    private Health health;
    private bool hasPlayed;

    private void Awake()
    {
        health = GetComponent<Health>();
    }

    private void OnEnable()
    {
        health.Died += PlayDeathEffect;
    }

    private void OnDisable()
    {
        health.Died -= PlayDeathEffect;
    }

    private void PlayDeathEffect()
    {
        if (hasPlayed)
            return;

        hasPlayed = true;

        GameObject deadEnemy = Instantiate(
            deadEnemyPrefab,
            transform.position,
            transform.rotation
        );

        Rigidbody body = deadEnemy.GetComponent<Rigidbody>();

        if (body != null)
        {
            Vector3 impulse =
                Vector3.up * upwardImpulse +
                Random.insideUnitSphere * randomImpulse;

            // body.AddForce(impulse, ForceMode.Impulse);
            body.AddExplosionForce(randomImpulse, player.position, (player.position - transform.position).magnitude * 2.0f);

            Vector3 torque = Random.insideUnitSphere * randomTorque;
            body.AddTorque(torque, ForceMode.Impulse);
        }

        Destroy(deadEnemy, lifetime);

        // The original enemy is no longer needed.
        Destroy(gameObject);
    }
}
