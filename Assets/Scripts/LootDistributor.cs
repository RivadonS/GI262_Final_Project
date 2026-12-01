using System.Collections.Generic;
using UnityEngine;

public class LootDistributor : MonoBehaviour
{
    [Header("Item & Chest Pool Settings")]
    public ItemPickup itemPickupPrefab;
    public TreasureChest chestPrefab;
    [Range(0f, 100f)] public float chestRatio = 50f;
    public List<Item> randomItemPool = new List<Item>();
    public List<KeyItem> availableKeys = new List<KeyItem>();

    public void DistributeLoot(
        List<ChunkManager> phase1Chunks, ChunkManager checkpoint,
        List<ChunkManager> phase2Chunks, ChunkManager endgame)
    {
        // 1. บังคับเสกกุญแจก่อนถึงจุดที่ล็อคเสมอ (Anti-Softlock)
        EnsureProgressionKeys(phase1Chunks, checkpoint, phase2Chunks, endgame);

        // 2. รวม Chunk ทั้งหมดแล้วเสกหีบ/ไอเทมทั่วไปลงจุดที่ยังว่าง
        List<ChunkManager> allChunks = new List<ChunkManager>();
        allChunks.AddRange(phase1Chunks);
        if (checkpoint != null) allChunks.Add(checkpoint);
        allChunks.AddRange(phase2Chunks);
        if (endgame != null) allChunks.Add(endgame);

        PopulateRemainingItems(allChunks);
    }

    private void EnsureProgressionKeys(
        List<ChunkManager> phase1Chunks, ChunkManager checkpoint,
        List<ChunkManager> phase2Chunks, ChunkManager endgame)
    {
        if (checkpoint != null)
        {
            CheckpointFlag flag = checkpoint.GetComponentInChildren<CheckpointFlag>();
            if (flag != null && flag.IsLocked)
            {
                KeyItem key = FindKeyByTargetID(flag.LockID);
                if (key != null)
                    SpawnGuaranteedKey(key, phase1Chunks, $"Checkpoint (LockID: {flag.LockID})");
                else
                    Debug.LogError($"[Anti-Softlock] เสาธงล็อคด้วย ID {flag.LockID} แต่ไม่มี KeyItem รหัสนี้ใน Available Keys!");
            }
        }

        if (endgame != null)
        {
            EndGameGoal goal = endgame.GetComponentInChildren<EndGameGoal>();
            if (goal != null && goal.IsLocked)
            {
                KeyItem key = FindKeyByTargetID(goal.LockID);
                if (key != null)
                {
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
                if (node != null && !node.isOccupied) freeNodes.Add(node);
            }
        }

        if (freeNodes.Count > 0)
        {
            ItemSpawnPoint chosenNode = freeNodes[Random.Range(0, freeNodes.Count)];
            SpawnAtNode(chosenNode, key);
            Debug.Log($"[Anti-Softlock] บังคับเสกกุญแจ [{key.ItemName}] สำหรับปลดล็อค {debugTargetName} เรียบร้อย!");
            return true;
        }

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

    private void PopulateRemainingItems(List<ChunkManager> allChunks)
    {
        foreach (ChunkManager chunk in allChunks)
        {
            if (chunk == null) continue;

            foreach (ItemSpawnPoint node in chunk.itemSpawnPoints)
            {
                if (node == null || node.isOccupied) continue;

                if (Random.Range(0f, 100f) <= node.spawnChance)
                {
                    Item itemToSpawn = node.specificItem;
                    if (itemToSpawn == null && randomItemPool.Count > 0)
                    {
                        itemToSpawn = randomItemPool[Random.Range(0, randomItemPool.Count)];
                    }

                    if (itemToSpawn != null) SpawnAtNode(node, itemToSpawn);
                }
            }
        }
    }

    private void SpawnAtNode(ItemSpawnPoint node, Item item)
    {
        node.isOccupied = true;

        bool spawnAsChest = node.spawnMode switch
        {
            ItemSpawnMode.ChestOnly => true,
            ItemSpawnMode.GroundOnly => false,
            _ => Random.Range(0f, 100f) <= chestRatio
        };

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
}