using UnityEngine;

public enum ItemSpawnMode
{
    Random,     // สุ่มว่าจะเป็นหีบสมบัติหรือไอเทมตกบนพื้น
    ChestOnly,  // บังคับเกิดเป็นหีบสมบัติเท่านั้น
    GroundOnly  // บังคับเกิดเป็นไอเทมตกบนพื้นเท่านั้น
}

public class ItemSpawnPoint : MonoBehaviour
{
    [Header("Spawn Configuration")]
    public ItemSpawnMode spawnMode = ItemSpawnMode.Random;
    [Range(0f, 100f)] public float spawnChance = 70f; // โอกาสเกิดของจุดนี้ (0-100%)

    [Header("Optional Override")]
    [Tooltip("หากใส่ไอเทมเจาะจงไว้ จุดนี้จะเสกไอเทมชิ้นนี้แทนการสุ่มจากคลังกลาง")]
    public Item specificItem;

    // สถานะให้ MapGenerator ใช้เช็กว่าจุดนี้ถูกใช้เสกของไปแล้วหรือยัง (กันเสกทับซ้อน)
    [HideInInspector] public bool isOccupied = false;

    private void OnDrawGizmos()
    {
        // วาดกล่องสีเหลืองทองในหน้า Scene เพื่อแยกจากจุดเกิดศัตรู (เขียว/ฟ้า)
        Gizmos.color = new Color(1f, 0.85f, 0f, 0.55f);
        Gizmos.DrawCube(transform.position, new Vector3(0.8f, 0.8f, 0.8f));
    }
}