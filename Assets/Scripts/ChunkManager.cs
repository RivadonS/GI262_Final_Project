using System.Collections.Generic;
using UnityEngine;

public class ChunkManager : MonoBehaviour
{
    [Header("Chunk References")]
    public Transform endPoint;
    public List<EnemySpawnPoint> enemySpawnPoints = new List<EnemySpawnPoint>();
    public List<ItemSpawnPoint> itemSpawnPoints = new List<ItemSpawnPoint>();

    private void OnValidate()
    {
        if (endPoint == null)
        {
            endPoint = transform.Find("EndPoint");
        }
    }

    // คลิกขวาที่ชื่อ Component หรือกดจุด 3 จุดมุมขวาบน เพื่อดึงจุดเกิดทั้งหมดใน Chunk อัตโนมัติ
    [ContextMenu("Auto-Find All Spawn Points")]
    public void AutoFindSpawnPoints()
    {
        enemySpawnPoints = new List<EnemySpawnPoint>(GetComponentsInChildren<EnemySpawnPoint>(true));
        itemSpawnPoints = new List<ItemSpawnPoint>(GetComponentsInChildren<ItemSpawnPoint>(true));
        Debug.Log($"[{gameObject.name}] ดึงจุดเกิดศัตรู {enemySpawnPoints.Count} จุด และจุดเกิดไอเทม {itemSpawnPoints.Count} จุดเรียบร้อย!");
    }

    public void InitializeChunk()
    {
        if (endPoint == null) endPoint = transform.Find("EndPoint");

        // ล้างช่องว่าง (Missing/Null) ทิ้งโดยไม่บังคับดึงใหม่ เผื่อกรณีตั้งใจลบจุดเกิดบางจุดออก
        enemySpawnPoints.RemoveAll(node => node == null);
        itemSpawnPoints.RemoveAll(node => node == null);
    }
}