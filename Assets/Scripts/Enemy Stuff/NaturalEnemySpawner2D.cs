using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class NaturalEnemySpawner2D : MonoBehaviour
{
    [Header("References")]
    public Transform player;
    public GameObject enemyPrefab;
    public LayerMask obstacleLayer; // Prevents spawning inside walls or tight props

    [Header("Spawn Ring (Minecraft Style)")]
    public float minSpawnDistance = 12f; // Just outside camera view
    public float maxSpawnDistance = 24f; // Outer spawn boundary
    public float despawnDistance = 32f;  // Despawns enemies that get too far away

    [Header("Mob Cap & Timing")]
    public int maxActiveEnemies = 10;
    public float spawnInterval = 3f;
    public float spawnCheckRadius = 0.5f; // Match your enemy's collider radius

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
        if (player == null || enemyPrefab == null) return;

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
        // Try up to 10 random spots in the ring to find a valid NavMesh position
        for (int i = 0; i < 10; i++)
        {
            Vector2 randomDir = Random.insideUnitCircle.normalized;
            float randomDist = Random.Range(minSpawnDistance, maxSpawnDistance);
            Vector2 candidatePos = (Vector2)player.position + randomDir * randomDist;

            // Project candidate point onto the 2D NavMesh
            if (NavMesh.SamplePosition(candidatePos, out NavMeshHit hit, 2f, NavMesh.AllAreas))
            {
                Vector2 spawnPos = new Vector2(hit.position.x, hit.position.y);

                // Double-check distance after NavMesh snapping and make sure no walls overlap
                float finalDist = Vector2.Distance(player.position, spawnPos);
                bool hitsObstacle = Physics2D.OverlapCircle(spawnPos, spawnCheckRadius, obstacleLayer) != null;

                if (finalDist >= minSpawnDistance && !hitsObstacle)
                {
                    GameObject newEnemy = Instantiate(enemyPrefab, spawnPos, Quaternion.identity);
                    activeEnemies.Add(newEnemy);
                    return;
                }
            }
        }
    }

    private void CleanupAndDespawn()
    {
        for (int i = activeEnemies.Count - 1; i >= 0; i--)
        {
            // Remove destroyed enemies from the list
            if (activeEnemies[i] == null)
            {
                activeEnemies.RemoveAt(i);
                continue;
            }

            // Despawn enemies that are far away
            float dist = Vector2.Distance(player.position, activeEnemies[i].transform.position);
            if (dist > despawnDistance)
            {
                Destroy(activeEnemies[i]);
                activeEnemies.RemoveAt(i);
            }
        }
    }

    // Visualizes the spawn and despawn rings in the Scene view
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