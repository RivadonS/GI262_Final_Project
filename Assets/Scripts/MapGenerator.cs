using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class WeightedChunk
{
    public ChunkManager chunkPrefab;
    [Tooltip("น้ำหนักโอกาสออกตั้งต้น (เลขยิ่งเยอะ ยิ่งออกบ่อย)")]
    [Range(1f, 100f)] public float baseWeight = 50f;

    [HideInInspector] public float currentWeight;
    [HideInInspector] public int spawnCount;

    public void ResetStats()
    {
        currentWeight = baseWeight;
        spawnCount = 0;
    }
}

public class MapGenerator : MonoBehaviour
{
    [Header("Stage Structure (โครงสร้างด่าน)")]
    public ChunkManager startChunk;          // จุดเริ่มต้น (Safe Zone)
    public int chunksBeforeCheckpoint = 3;   // จำนวน Chunk สุ่มก่อนถึงจุดเซฟ
    public ChunkManager checkpointChunk;     // จุดเซฟกลางด่าน (เสาธง)
    public int chunksAfterCheckpoint = 3;    // จำนวน Chunk สุ่มหลังผ่านจุดเซฟ
    public ChunkManager endgameChunk;        // จุดจบด่าน (ปราสาท)

    [Header("Random Pool & Rate Decay")]
    public List<WeightedChunk> normalChunkPool = new List<WeightedChunk>();
    [Tooltip("ตัวคูณลดเรทเมื่อ Chunk นั้นออกไปแล้ว (0.5 = โอกาสออกลดลงครึ่งหนึ่งทุกครั้งที่ออก)")]
    [Range(0.1f, 0.9f)] public float weightDecayFactor = 0.5f;

    [Header("Spawn Position")]
    public Transform startPosition;

    [Header("Enemy Pool Settings")]
    public GameObject[] groundEnemies;
    public GameObject[] flyingEnemies;

    [Header("Item & Chest Pool Settings")]
    public ItemPickup itemPickupPrefab;      // Prefab ไอเทมตกตามพื้น
    public TreasureChest chestPrefab;        // Prefab หีบสมบัติ
    [Range(0f, 100f)] public float chestRatio = 50f; // โอกาสออกเป็นหีบสมบัติ (เมื่อโหมดเป็น Random)
    public List<Item> randomItemPool = new List<Item>();      // คลังอาวุธ/ไอเทมทั่วไปสำหรับสุ่มใส่หีบหรือพื้น
    public List<KeyItem> availableKeys = new List<KeyItem>(); // คลังกุญแจทั้งหมดในเกม (ใช้สำหรับระบบกันด่านตัน)

    private List<EnemySpawnPoint> allEnemySpawnPoints = new List<EnemySpawnPoint>();

    private void Start()
    {
        GenerateMap();
    }

    private void Update()
    {
        HandleEnemyRespawns();
    }

    public void GenerateMap()
    {
        allEnemySpawnPoints.Clear();

        foreach (var entry in normalChunkPool)
        {
            entry.ResetStats();
        }

        Vector3 nextSpawnPos = startPosition.position;

        // แยกเก็บลิสต์ Chunk ตามช่วงของด่าน เพื่อใช้คำนวณตำแหน่งวางกุญแจกันด่านตัน
        List<ChunkManager> phase1Chunks = new List<ChunkManager>();
        List<ChunkManager> phase2Chunks = new List<ChunkManager>();
        ChunkManager spawnedCheckpoint = null;
        ChunkManager spawnedEndgame = null;

        // 1. วาง Start Chunk
        if (startChunk != null)
        {
            ChunkManager startInstance = PlaceChunk(startChunk, ref nextSpawnPos);
            phase1Chunks.Add(startInstance);
        }

        // 2. สุ่มวาง Chunk ช่วงแรก (ก่อน Checkpoint)
        for (int i = 0; i < chunksBeforeCheckpoint; i++)
        {
            ChunkManager chosen = GetWeightedRandomChunk();
            if (chosen != null)
            {
                ChunkManager instance = PlaceChunk(chosen, ref nextSpawnPos);
                phase1Chunks.Add(instance);
            }
        }

        // 3. วาง Checkpoint Chunk
        if (checkpointChunk != null)
        {
            spawnedCheckpoint = PlaceChunk(checkpointChunk, ref nextSpawnPos);
        }

        // 4. สุ่มวาง Chunk ช่วงหลัง (หลัง Checkpoint)
        for (int i = 0; i < chunksAfterCheckpoint; i++)
        {
            ChunkManager chosen = GetWeightedRandomChunk();
            if (chosen != null)
            {
                ChunkManager instance = PlaceChunk(chosen, ref nextSpawnPos);
                phase2Chunks.Add(instance);
            }
        }

        // 5. วาง Endgame Chunk ปิดท้ายด่าน
        if (endgameChunk != null)
        {
            spawnedEndgame = PlaceChunk(endgameChunk, ref nextSpawnPos);
        }

        // 6. ระบบกันด่านตัน (Anti-Softlock): บังคับเสกกุญแจก่อนถึงจุดที่ล็อคเสมอ
        EnsureProgressionKeys(phase1Chunks, spawnedCheckpoint, phase2Chunks, spawnedEndgame);

        // 7. เสกหีบสมบัติและไอเทมทั่วไปลงในจุดเกิดที่ยังว่างอยู่
        List<ChunkManager> allChunks = new List<ChunkManager>();
        allChunks.AddRange(phase1Chunks);
        if (spawnedCheckpoint != null) allChunks.Add(spawnedCheckpoint);
        allChunks.AddRange(phase2Chunks);
        if (spawnedEndgame != null) allChunks.Add(spawnedEndgame);

        PopulateRemainingItems(allChunks);
    }

    private ChunkManager PlaceChunk(ChunkManager prefab, ref Vector3 spawnPos)
    {
        ChunkManager newChunk = Instantiate(prefab, spawnPos, Quaternion.identity, transform);
        newChunk.InitializeChunk();

        if (newChunk.enemySpawnPoints != null && newChunk.enemySpawnPoints.Count > 0)
        {
            allEnemySpawnPoints.AddRange(newChunk.enemySpawnPoints);
        }

        if (newChunk.endPoint != null)
        {
            spawnPos = newChunk.endPoint.position;
        }
        else
        {
            Debug.LogError($"Chunk {newChunk.name} ไม่มี EndPoint! ด่านถัดไปจะต่อไม่ติด");
        }

        return newChunk;
    }

    // --- ระบบกันด่านตัน (Anti-Softlock System) ---
    private void EnsureProgressionKeys(
        List<ChunkManager> phase1Chunks, ChunkManager checkpoint,
        List<ChunkManager> phase2Chunks, ChunkManager endgame)
    {
        // เช็กเสาธง Checkpoint ว่าล็อคอยู่หรือไม่
        if (checkpoint != null)
        {
            CheckpointFlag flag = checkpoint.GetComponentInChildren<CheckpointFlag>();
            if (flag != null && flag.IsLocked)
            {
                KeyItem key = FindKeyByTargetID(flag.LockID);
                if (key != null)
                {
                    SpawnGuaranteedKey(key, phase1Chunks, $"Checkpoint (LockID: {flag.LockID})");
                }
                else
                {
                    Debug.LogError($"[Anti-Softlock] เสาธงล็อคด้วย ID {flag.LockID} แต่ไม่มี KeyItem รหัสนี้ใน Available Keys!");
                }
            }
        }

        // เช็กประตู/ปราสาท Endgame ว่าล็อคอยู่หรือไม่
        if (endgame != null)
        {
            EndGameGoal goal = endgame.GetComponentInChildren<EndGameGoal>();
            if (goal != null && goal.IsLocked)
            {
                KeyItem key = FindKeyByTargetID(goal.LockID);
                if (key != null)
                {
                    // พยายามเสกกุญแจปราสาทไว้ในช่วงหลัง Checkpoint ก่อน ถ้าไม่มีจุดว่างค่อยถอยไปหาช่วงแรก
                    List<ChunkManager> preferredZone = new List<ChunkManager>(phase2Chunks);
                    if (checkpoint != null) preferredZone.Add(checkpoint);

                    bool spawned = SpawnGuaranteedKey(key, preferredZone, $"Endgame (LockID: {goal.LockID})");
                    if (!spawned)
                    {
                        SpawnGuaranteedKey(key, phase1Chunks, $"Endgame Fallback (LockID: {goal.LockID})");
                    }
                }
                else
                {
                    Debug.LogError($"[Anti-Softlock] ปราสาทจบด่านล็อคด้วย ID {goal.LockID} แต่ไม่มี KeyItem รหัสนี้ใน Available Keys!");
                }
            }
        }
    }

    private bool SpawnGuaranteedKey(KeyItem key, List<ChunkManager> candidateChunks, string debugTargetName)
    {
        List<ItemSpawnPoint> freeNodes = new List<ItemSpawnPoint>();
        foreach (ChunkManager chunk in candidateChunks)
        {
            if (chunk == null) continue;
            foreach (ItemSpawnPoint node in chunk.itemSpawnPoints)
            {
                if (node != null && !node.isOccupied)
                {
                    freeNodes.Add(node);
                }
            }
        }

        if (freeNodes.Count > 0)
        {
            ItemSpawnPoint chosenNode = freeNodes[Random.Range(0, freeNodes.Count)];
            SpawnAtNode(chosenNode, key);
            Debug.Log($"[Anti-Softlock] บังคับเสกกุญแจ [{key.ItemName}] สำหรับปลดล็อค {debugTargetName} เรียบร้อย!");
            return true;
        }

        // กรณีฉุกเฉิน: หากผู้สร้างลืมวาง ItemSpawnPoint ใน Chunk ช่วงนั้นเลย ให้เสกวางบนพื้นของ Chunk แทนเพื่อกันด่านตัน 100%
        if (candidateChunks.Count > 0 && itemPickupPrefab != null)
        {
            ChunkManager fallbackChunk = candidateChunks[Random.Range(0, candidateChunks.Count)];
            Vector3 fallbackPos = fallbackChunk.transform.position + new Vector3(2f, 1.5f, 0f);
            ItemPickup pickup = Instantiate(itemPickupPrefab, fallbackPos, Quaternion.identity, fallbackChunk.transform);
            pickup.SetItem(key);
            Debug.LogWarning($"[Anti-Softlock] ไม่พบ ItemSpawnPoint ว่าง จึงเสกกุญแจ [{key.ItemName}] ฉุกเฉินที่ {fallbackChunk.name}");
            return true;
        }

        return false;
    }

    private KeyItem FindKeyByTargetID(int targetID)
    {
        foreach (KeyItem key in availableKeys)
        {
            if (key != null && key.UnlockTargetID == targetID) return key;
        }
        return null;
    }

    // --- ระบบเสกไอเทมและหีบสมบัติทั่วไป ---
    private void PopulateRemainingItems(List<ChunkManager> allChunks)
    {
        foreach (ChunkManager chunk in allChunks)
        {
            if (chunk == null) continue;

            foreach (ItemSpawnPoint node in chunk.itemSpawnPoints)
            {
                if (node == null || node.isOccupied) continue;

                // สุ่มโอกาสเกิดตามค่า spawnChance ของจุดนั้น
                if (Random.Range(0f, 100f) <= node.spawnChance)
                {
                    Item itemToSpawn = node.specificItem;
                    if (itemToSpawn == null && randomItemPool.Count > 0)
                    {
                        itemToSpawn = randomItemPool[Random.Range(0, randomItemPool.Count)];
                    }

                    if (itemToSpawn != null)
                    {
                        SpawnAtNode(node, itemToSpawn);
                    }
                }
            }
        }
    }

    private void SpawnAtNode(ItemSpawnPoint node, Item item)
    {
        node.isOccupied = true;

        bool spawnAsChest = false;
        if (node.spawnMode == ItemSpawnMode.ChestOnly) spawnAsChest = true;
        else if (node.spawnMode == ItemSpawnMode.GroundOnly) spawnAsChest = false;
        else spawnAsChest = (Random.Range(0f, 100f) <= chestRatio);

        if (spawnAsChest && chestPrefab != null)
        {
            TreasureChest chest = Instantiate(chestPrefab, node.transform.position, Quaternion.identity, node.transform);
            chest.AddItemToChest(item);
        }
        else if (itemPickupPrefab != null)
        {
            ItemPickup pickup = Instantiate(itemPickupPrefab, node.transform.position, Quaternion.identity, node.transform);
            pickup.SetItem(item);
        }
    }

    // --- ระบบสุ่ม Chunk แบบปรับเรทอัตโนมัติ ---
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

    // --- ระบบ Respawn ศัตรู ---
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
        if (targetPool.Length == 0) return;

        int randomIndex = Random.Range(0, targetPool.Length);
        GameObject spawned = Instantiate(targetPool[randomIndex], node.transform.position, Quaternion.identity);

        node.activeEnemy = spawned;
        node.currentSpawnCount++;
    }
}