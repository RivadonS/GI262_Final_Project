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