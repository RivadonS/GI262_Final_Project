using System.Collections.Generic;
using UnityEngine;

public class EnemySpawnManager : MonoBehaviour
{
    [Header("Enemy Pool Settings")]
    public GameObject[] groundEnemies;
    public GameObject[] flyingEnemies;

    private List<EnemySpawnPoint> allEnemySpawnPoints = new List<EnemySpawnPoint>();

    private void Update()
    {
        HandleEnemyRespawns();
    }

    public void ClearSpawnPoints()
    {
        allEnemySpawnPoints.Clear();
    }

    public void RegisterSpawnPoints(List<EnemySpawnPoint> points)
    {
        if (points != null && points.Count > 0)
        {
            allEnemySpawnPoints.AddRange(points);
        }
    }

    private void HandleEnemyRespawns()
    {
        foreach (EnemySpawnPoint node in allEnemySpawnPoints)
        {
            if (node == null || node.currentSpawnCount >= node.maxSpawns) continue;

            if (node.activeEnemy == null)
            {
                node.respawnTimer += Time.deltaTime;
                if (node.respawnTimer >= node.respawnDelay)
                {
                    SpawnEnemiesAtNode(node);
                    node.respawnTimer = 0f;
                }
            }
        }
    }

    public void SpawnEnemiesAtNode(EnemySpawnPoint node)
    {
        GameObject[] targetPool = (node.nodeType == SpawnNodeType.Ground) ? groundEnemies : flyingEnemies;
        if (targetPool == null || targetPool.Length == 0) return;

        int randomIndex = Random.Range(0, targetPool.Length);
        GameObject spawned = Instantiate(targetPool[randomIndex], node.transform.position, Quaternion.identity);

        node.activeEnemy = spawned;
        node.currentSpawnCount++;
    }
}