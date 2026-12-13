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
    if (player == null)
    {
        Debug.LogError("[Spawner] Player reference is NULL! Tag your player 'Player' or drag it into the Inspector.");
        return;
    }

    for (int i = 0; i < 10; i++)
    {
        Vector2 randomDir = Random.insideUnitCircle.normalized;
        float randomDist = Random.Range(minSpawnDistance, maxSpawnDistance);
        Vector2 candidatePos = (Vector2)player.position + randomDir * randomDist;

        if (!NavMesh.SamplePosition(candidatePos, out NavMeshHit hit, 2f, NavMesh.AllAreas))
        {
            Debug.Log($"[Spawner] Attempt {i}: No baked NavMesh within 2 units of {candidatePos}. Check NavMesh Z=0 and bake.");
            continue;
        }

        Vector2 spawnPos = new Vector2(hit.position.x, hit.position.y);
        float finalDist = Vector2.Distance(player.position, spawnPos);
        Collider2D obstacleHit = Physics2D.OverlapCircle(spawnPos, spawnCheckRadius, obstacleLayer);

        if (finalDist < minSpawnDistance)
        {
            Debug.Log($"[Spawner] Attempt {i}: Snapped point {spawnPos} is too close to player ({finalDist:F1} < {minSpawnDistance}).");
            continue;
        }

        if (obstacleHit != null)
        {
            Debug.Log($"[Spawner] Attempt {i}: Blocked by collider '{obstacleHit.name}' on layer '{LayerMask.LayerToName(obstacleHit.gameObject.layer)}'.");
            continue;
        }

        GameObject prefabToSpawn = GetEnemyForPosition(spawnPos);
        if (prefabToSpawn == null)
        {
            Collider2D biomeHit = Physics2D.OverlapPoint(spawnPos, biomeLayer);
            string biomeInfo = biomeHit != null ? $"Biome '{biomeHit.name}'" : "No BiomeZone2D hit";
            Debug.Log($"[Spawner] Attempt {i}: No enemy prefab returned at {spawnPos} ({biomeInfo}). Check biomeEnemies & defaultEnemies.");
            continue;
        }

        Vector3 finalSpawnPos = new Vector3(spawnPos.x, spawnPos.y, player.position.z);
        GameObject newEnemy = Instantiate(prefabToSpawn, finalSpawnPos, Quaternion.identity);

        if (newEnemy.TryGetComponent(out RoamBehaviour roam))
        {
            roam.player = player;
            roam.obstacleLayer = obstacleLayer;
        }

        Collider2D zoneHit = Physics2D.OverlapPoint(spawnPos, biomeLayer);
        if (zoneHit != null && zoneHit.TryGetComponent(out BiomeZone2D biome))
        {
            int areaIndex = NavMesh.GetAreaFromName(biome.navMeshAreaName);
            if (areaIndex != -1 && newEnemy.TryGetComponent(out NavMeshAgent agent))
            {
                agent.areaMask = 1 << areaIndex;
            }
        }

        Debug.Log($"[Spawner] SUCCESS: Spawned '{newEnemy.name}' at {finalSpawnPos}");
        activeEnemies.Add(newEnemy);
        return;
    }
}

    private GameObject GetEnemyForPosition(Vector2 pos)
{
    Collider2D biomeHit = Physics2D.OverlapPoint(pos, biomeLayer);
    if (biomeHit != null && biomeHit.TryGetComponent(out BiomeZone2D biome))
    {
        GameObject biomeEnemy = biome.GetRandomEnemy();
        if (biomeEnemy != null) return biomeEnemy;
    }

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