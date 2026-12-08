using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class NaturalEnemySpawner2D : MonoBehaviour
{
    [Header("References")]
    public Transform player;
    public LayerMask obstacleLayer; // Walls and solid props
    public LayerMask biomeLayer;    // Dedicated layer for your Biome Zone triggers

    [Header("Fallback Enemies (Outside Any Biome)")]
    public List<EnemySpawnEntry> defaultEnemies = new List<EnemySpawnEntry>();

    [Header("Spawn Ring (Minecraft Style)")]
    public float minSpawnDistance = 12f;
    public float maxSpawnDistance = 24f;
    public float despawnDistance = 32f;

    [Header("Mob Cap & Timing")]
    public int maxActiveEnemies = 10;
    public float spawnInterval = 3f;
    public float spawnCheckRadius = 0.5f;

    private List<GameObject> activeEnemies = new List<GameObject>();
    private float spawnTimer;

    void Start()
    {
        if (player == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null) player = playerObj.transform;
        }
    }

    void Update()
    {
        if (player == null) return;

        CleanupAndDespawn();

        spawnTimer += Time.deltaTime;
        if (spawnTimer >= spawnInterval && activeEnemies.Count < maxActiveEnemies)
        {
            TrySpawnEnemy();
            spawnTimer = 0f;
        }
    }

    private void TrySpawnEnemy()
    {
        for (int i = 0; i < 10; i++)
        {
            Vector2 randomDir = Random.insideUnitCircle.normalized;
            float randomDist = Random.Range(minSpawnDistance, maxSpawnDistance);
            Vector2 candidatePos = (Vector2)player.position + randomDir * randomDist;

            if (NavMesh.SamplePosition(candidatePos, out NavMeshHit hit, 2f, NavMesh.AllAreas))
            {
                Vector2 spawnPos = new Vector2(hit.position.x, hit.position.y);
                float finalDist = Vector2.Distance(player.position, spawnPos);
                bool hitsObstacle = Physics2D.OverlapCircle(spawnPos, spawnCheckRadius, obstacleLayer) != null;

                if (finalDist >= minSpawnDistance && !hitsObstacle)
                {
                    GameObject prefabToSpawn = GetEnemyForPosition(spawnPos);
                    if (prefabToSpawn == null) continue;

                    Vector3 finalSpawnPos = new Vector3(spawnPos.x, spawnPos.y, player.position.z);
                    GameObject newEnemy = Instantiate(prefabToSpawn, finalSpawnPos, Quaternion.identity);
                    activeEnemies.Add(newEnemy);
                    return;
                }
            }
        }
    }

    private GameObject GetEnemyForPosition(Vector2 pos)
    {
        // Check if the candidate spawn point is inside a BiomeZone2D trigger
        Collider2D biomeHit = Physics2D.OverlapPoint(pos, biomeLayer);
        if (biomeHit != null)
        {
            BiomeZone2D biome = biomeHit.GetComponent<BiomeZone2D>();
            if (biome != null)
            {
                return biome.GetRandomEnemy();
            }
        }

        // Fallback if no biome zone exists at this spot
        return GetWeightedRandom(defaultEnemies);
    }

    private GameObject GetWeightedRandom(List<EnemySpawnEntry> entries)
    {
        if (entries == null || entries.Count == 0) return null;

        int totalWeight = 0;
        foreach (var entry in entries)
        {
            if (entry.enemyPrefab != null)
                totalWeight += entry.spawnWeight;
        }

        if (totalWeight <= 0) return null;

        int roll = Random.Range(0, totalWeight);
        int current = 0;

        foreach (var entry in entries)
        {
            if (entry.enemyPrefab == null) continue;
            current += entry.spawnWeight;
            if (roll < current)
                return entry.enemyPrefab;
        }

        return null;
    }

    private void CleanupAndDespawn()
    {
        for (int i = activeEnemies.Count - 1; i >= 0; i--)
        {
            if (activeEnemies[i] == null)
            {
                activeEnemies.RemoveAt(i);
                continue;
            }

            float dist = Vector2.Distance(player.position, activeEnemies[i].transform.position);
            if (dist > despawnDistance)
            {
                Destroy(activeEnemies[i]);
                activeEnemies.RemoveAt(i);
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (player == null) return;

        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(player.position, minSpawnDistance);

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(player.position, maxSpawnDistance);

        Gizmos.color = Color.gray;
        Gizmos.DrawWireSphere(player.position, despawnDistance);
    }
}