using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class EnemySpawnEntry
{
    public GameObject enemyPrefab;
    [Range(1, 100)]
    public int spawnWeight = 50; // Higher = more common in this biome
}

[RequireComponent(typeof(Collider2D))]
public class BiomeZone2D : MonoBehaviour
{
    public string navMeshAreaName = "Forest";
    public List<EnemySpawnEntry> biomeEnemies = new List<EnemySpawnEntry>();

    private void Reset()
    {
        // Automatically ensure the collider acts as a non-solid trigger zone
        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;
    }

    public GameObject GetRandomEnemy()
    {
        if (biomeEnemies == null || biomeEnemies.Count == 0) return null;

        int totalWeight = 0;
        foreach (var entry in biomeEnemies)
        {
            if (entry.enemyPrefab != null)
                totalWeight += entry.spawnWeight;
        }

        if (totalWeight <= 0) return null;

        int roll = Random.Range(0, totalWeight);
        int current = 0;

        foreach (var entry in biomeEnemies)
        {
            if (entry.enemyPrefab == null) continue;
            current += entry.spawnWeight;
            if (roll < current)
                return entry.enemyPrefab;
        }

        return null;
    }
}