using UnityEngine;

public class SoundManager : MonoBehaviour
{
    void Awake()
    {
        // ป้องกันไม่ให้ Object นี้ถูกทำลายเมื่อเปลี่ยนฉาก
        DontDestroyOnLoad(gameObject);
    }
}