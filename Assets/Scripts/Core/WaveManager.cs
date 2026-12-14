
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.AI;

public class WaveManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameManager gameManager;
    [SerializeField] private Transform player;
    [SerializeField] private Health playerHealth;
    [SerializeField] private TMP_Text waveText;
    [SerializeField] private TMP_Text hintText;

    [Header("Enemy Prefabs")]
    [SerializeField] private GameObject[] enemyPrefabs;

    [Header("Wave Settings")]
    [SerializeField] private int wavesWithoutEnemiesExceptFirst = 2;  // How many waves contain only the first type of enemies.
    [SerializeField] private int startingEnemyCount = 3;
    [SerializeField] private int enemiesAddedPerWave = 1;
    [SerializeField] private int randomVariation = 1;
    [SerializeField] private float waveAnnouncementDuration = 2f;
    [SerializeField] private float timeBetweenWaves = 3f;

    [Header("Spawn Settings")]
    [SerializeField] private float minSpawnDistance = 12f;
    [SerializeField] private float maxSpawnDistance = 22f;
    [SerializeField] private float navMeshSampleRadius = 4f;
    [SerializeField] private int spawnAttempts = 30;

    private int currentWave;

    private void Start()
    {
        if (!ValidateReferences())
            return;

        waveText.gameObject.SetActive(false);

        StartCoroutine(RunWaves());
    }

    private bool ValidateReferences()
    {
        if (gameManager == null ||
            player == null ||
            playerHealth == null ||
            waveText == null ||
            enemyPrefabs == null ||
            enemyPrefabs.Length == 0)
        {
            Debug.LogError(
                "WaveManager: One or more references are missing!"
            );

            return false;
        }

        return true;
    }

    private IEnumerator RunWaves()
    {
        // Let GameManager register the Player first.
        yield return null;

        while (gameManager.CurrentState == GameManager.GameState.Playing)
        {
            currentWave++;
            gameManager.SetCurrentWave(currentWave);

            playerHealth.RestoreToFull();

            ShowWaveAnnouncement();

            yield return new WaitForSeconds(
                waveAnnouncementDuration * (currentWave == 1 ? 6.0f : 1.0f)
            );

            waveText.gameObject.SetActive(false);
            hintText.gameObject.SetActive(false);

            int enemyCount = CalculateEnemyCount();

            Debug.Log(
                $"Wave {currentWave}: spawning {enemyCount} enemies."
            );

            int spawnedCount = SpawnWave(enemyCount);

            if (spawnedCount == 0)
            {
                Debug.LogError(
                    "WaveManager: Failed to spawn any enemies. " +
                    "Check that the NavMesh is baked and spawn settings are valid."
                );

                yield break;
            }

            // Wait until every living enemy has been defeated.
            while (gameManager.CurrentState ==
                       GameManager.GameState.Playing &&
                   gameManager.AliveEnemies > 0)
            {
                yield return null;
            }

            if (gameManager.CurrentState !=
                GameManager.GameState.Playing)
            {
                yield break;
            }

            Debug.Log($"Волна {currentWave} пройдена!");

            yield return new WaitForSeconds(timeBetweenWaves);
        }
    }

    private void ShowWaveAnnouncement()
    {
        waveText.text = $"Волна {currentWave}";
        waveText.gameObject.SetActive(true);
    }

    private int CalculateEnemyCount()
    {
        int baseCount =
            startingEnemyCount +
            (currentWave - 1) * enemiesAddedPerWave;

        int variation = Random.Range(
            -randomVariation,
            randomVariation + 1
        );

        return Mathf.Max(1, baseCount + variation);
    }

    private int SpawnWave(int count)
    {
        int spawnedCount = 0;

        for (int i = 0; i < count; i++)
        {
            if (TrySpawnEnemy())
            {
                spawnedCount++;
            }
        }

        return spawnedCount;
    }

    private bool TrySpawnEnemy()
    {
        if (!TryFindSpawnPosition(out Vector3 spawnPosition))
            return false;

        GameObject prefab;
        if (currentWave > wavesWithoutEnemiesExceptFirst) {
            prefab = enemyPrefabs[
                Random.Range(0, enemyPrefabs.Length)
            ];
        } else
        {
            prefab = enemyPrefabs[0];
        }

        GameObject spawnedEnemy = Instantiate(
            prefab,
            spawnPosition,
            Quaternion.Euler(0f, Random.Range(0f, 360f), 0f)
        );

        Enemy enemy = spawnedEnemy.GetComponent<Enemy>();
        Team team = spawnedEnemy.GetComponent<Team>();

        if (enemy == null || team == null)
        {
            Debug.LogError(
                $"Enemy prefab {prefab.name} needs Enemy and Team components!"
            );

            Destroy(spawnedEnemy);
            return false;
        }

        enemy.SetTarget(player);
        enemy.GetComponent<EnemyDeathEffect>().player = player;

        gameManager.RegisterEntity(team);

        return true;
    }

    private bool TryFindSpawnPosition(out Vector3 result)
    {
        result = Vector3.zero;

        for (int i = 0; i < spawnAttempts; i++)
        {
            Vector3 direction = Random.insideUnitSphere.normalized;

            float distance = Random.Range(
                minSpawnDistance,
                maxSpawnDistance
            );

            Vector3 candidate = player.position + direction * distance;

            if (!NavMesh.SamplePosition(
                candidate,
                out NavMeshHit hit,
                navMeshSampleRadius,
                NavMesh.AllAreas))
            {
                continue;
            }

            float actualDistance = Vector3.Distance(
                player.position,
                hit.position
            );

            if (actualDistance < minSpawnDistance)
                continue;

            result = hit.position;
            return true;
        }

        return false;
    }
}
