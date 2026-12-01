using System.Collections.Generic;
using UnityEngine;

public class MapGenerator : MonoBehaviour
{
    [Header("Stage Structure (โครงสร้างด่าน)")]
    public ChunkManager startChunk;
    public int chunksBeforeCheckpoint = 3;
    public ChunkManager checkpointChunk;
    public int chunksAfterCheckpoint = 3;
    public ChunkManager endgameChunk;

    [Header("Random Pool & Rate Decay")]
    public List<WeightedChunk> normalChunkPool = new List<WeightedChunk>();
    [Range(0.1f, 0.9f)] public float weightDecayFactor = 0.5f;

    [Header("Spawn Position")]
    public Transform startPosition;

    [Header("Sub-Managers (ดึงอัตโนมัติถ้าอยู่ Object เดียวกัน)")]
    [SerializeField] private EnemySpawnManager enemyManager;
    [SerializeField] private LootDistributor lootDistributor;

    private void Awake()
    {
        if (enemyManager == null) enemyManager = GetComponent<EnemySpawnManager>();
        if (lootDistributor == null) lootDistributor = GetComponent<LootDistributor>();
    }

    private void Start()
    {
        GenerateMap();
    }

    public void GenerateMap()
    {
        if (enemyManager != null) enemyManager.ClearSpawnPoints();

        foreach (var entry in normalChunkPool)
        {
            entry.ResetStats();
        }

        Vector3 nextSpawnPos = startPosition.position;
        List<ChunkManager> phase1Chunks = new List<ChunkManager>();
        List<ChunkManager> phase2Chunks = new List<ChunkManager>();
        ChunkManager spawnedCheckpoint = null;
        ChunkManager spawnedEndgame = null;

        // 1. วาง Start Chunk
        if (startChunk != null)
            phase1Chunks.Add(PlaceChunk(startChunk, ref nextSpawnPos));

        // เพิ่ม 2 บรรทัดนี้: บังคับตั้งจุดเกิดเริ่มต้นให้ตรงกับจุดเริ่มแมปเสมอ
        PlayerStats playerStats = FindFirstObjectByType<PlayerStats>();
        if (playerStats != null && startPosition != null)
        {
            playerStats.SetCheckpoint(startPosition.position);
        }

        // 2. สุ่มวาง Chunk ช่วงแรก
        for (int i = 0; i < chunksBeforeCheckpoint; i++)
        {
            ChunkManager chosen = GetWeightedRandomChunk();
            if (chosen != null) phase1Chunks.Add(PlaceChunk(chosen, ref nextSpawnPos));
        }

        // 3. วาง Checkpoint Chunk
        if (checkpointChunk != null)
            spawnedCheckpoint = PlaceChunk(checkpointChunk, ref nextSpawnPos);

        // 4. สุ่มวาง Chunk ช่วงหลัง
        for (int i = 0; i < chunksAfterCheckpoint; i++)
        {
            ChunkManager chosen = GetWeightedRandomChunk();
            if (chosen != null) phase2Chunks.Add(PlaceChunk(chosen, ref nextSpawnPos));
        }

        // 5. วาง Endgame Chunk ปิดท้าย
        if (endgameChunk != null)
            spawnedEndgame = PlaceChunk(endgameChunk, ref nextSpawnPos);

        // 6. ส่งต่อให้ LootDistributor เสกกุญแจกันด่านตันและสุ่มไอเทม
        if (lootDistributor != null)
        {
            lootDistributor.DistributeLoot(phase1Chunks, spawnedCheckpoint, phase2Chunks, spawnedEndgame);
        }
    }

    private ChunkManager PlaceChunk(ChunkManager prefab, ref Vector3 spawnPos)
    {
        ChunkManager newChunk = Instantiate(prefab, spawnPos, Quaternion.identity, transform);
        newChunk.InitializeChunk();

        if (enemyManager != null)
        {
            enemyManager.RegisterSpawnPoints(newChunk.enemySpawnPoints);
        }

        if (newChunk.endPoint != null)
            spawnPos = newChunk.endPoint.position;
        else
            Debug.LogError($"Chunk {newChunk.name} ไม่มี EndPoint! ด่านถัดไปจะต่อไม่ติด");

        return newChunk;
    }

    private ChunkManager GetWeightedRandomChunk()
    {
        float totalWeight = 0f;
        foreach (var entry in normalChunkPool)
        {
            if (entry.chunkPrefab != null) totalWeight += entry.currentWeight;
        }

        if (totalWeight <= 0f) return null;

        float randomRoll = Random.Range(0f, totalWeight);
        float cumulativeWeight = 0f;

        foreach (var entry in normalChunkPool)
        {
            if (entry.chunkPrefab == null) continue;

            cumulativeWeight += entry.currentWeight;
            if (randomRoll <= cumulativeWeight)
            {
                entry.spawnCount++;
                entry.currentWeight = Mathf.Max(1f, entry.baseWeight * Mathf.Pow(weightDecayFactor, entry.spawnCount));
                return entry.chunkPrefab;
            }
        }

        return normalChunkPool[0].chunkPrefab;
    }
}