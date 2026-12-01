using UnityEngine;

public class FallZone : MonoBehaviour
{
    [Header("Tracking Settings")]
    [Tooltip("ติ๊กถูก = กล่องเหวจะเลื่อนตามแกน X ของ Player ตลอดเวลา (ใช้กับกล่องเดียวทั้งฉาก)\nติ๊กออก = กล่องอยู่นิ่งกับที่ (ใช้แปะใต้แต่ละ Chunk Prefab)")]
    [SerializeField] private bool followPlayerX = true;
    [SerializeField] private float fixedYPosition = -15f;

    private Transform playerTransform;

    private void Start()
    {
        if (followPlayerX)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                playerTransform = player.transform;
                transform.position = new Vector3(playerTransform.position.x, fixedYPosition, 0f);
            }
        }
    }

    private void LateUpdate()
    {
        if (followPlayerX && playerTransform != null)
        {
            // เลื่อนตามเฉพาะแกน X ของผู้เล่น ส่วนความลึกแกน Y ล็อกไว้คงที่
            transform.position = new Vector3(playerTransform.position.x, fixedYPosition, 0f);
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!collision.CompareTag("Player")) return;

        PlayerStats stats = collision.GetComponent<PlayerStats>();
        if (stats != null)
        {
            // หากผ่านธงแล้วจะกลับไปจุด Checkpoint ล่าสุด / หากยังไม่ผ่านจะกลับจุดเริ่มต้นทันที
            stats.Respawn();
        }
    }
}