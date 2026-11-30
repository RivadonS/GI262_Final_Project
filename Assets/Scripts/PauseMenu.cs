using UnityEngine;
using UnityEngine.InputSystem;     // สำหรับรับปุ่ม ESC
using UnityEngine.SceneManagement; // ต้องใช้ตัวนี้สำหรับการโหลดฉาก (Restart)

public class PauseMenu : MonoBehaviour
{
    [Header("Audio")]
    public AudioSource uiAudioSource; // เก็บอ้างอิงถึง AudioSource สำหรับเล่นเสียง UI และไฟล์เสียง (AudioClip) ที่ต้องการเล่นเมื่อกดปุ่ม
    public AudioClip clickSound;

    [Header("UI References")]
    public GameObject pauseMenuUI; // ลาก PauseMenuUI (Panel) มาใส่ช่องนี้

    [Header("Input")]
    public InputAction pauseAction;

    // ตัวแปรเช็คสถานะ (ใช้ static เผื่อสคริปต์อื่นอยากรู้ว่าเกมหยุดอยู่ไหม)
    public static bool GameIsPaused = false; 

    private void OnEnable()
    {
        pauseAction.Enable();
    }

    private void OnDisable()
    {
        pauseAction.Disable();
    }

    private void Update()
    {
        // ถัากดปุ่ม ESC เฟรมนี้
        if (pauseAction.WasPressedThisFrame())
        {
            if (InventoryUI.IsInventoryOpen)
            {
                if (InventoryUI.Instance != null) InventoryUI.Instance.CloseInventory();
                return;
            }
            if (GameIsPaused)
            {
                Resume(); // ถ้าหยุดอยู่ ให้เล่นต่อ
            }
            else
            {
                Pause(); // ถ้าเล่นอยู่ ให้หยุด
            }
        }
    }

    // ฟังก์ชันนี้ต้องเป็น public เพื่อให้ปุ่มใน UI มองเห็นและเรียกใช้ได้
    public void Resume()
    {
        pauseMenuUI.SetActive(false); // ปิดหน้าต่าง UI
        Time.timeScale = 1f;          // คืนเวลาให้เดินปกติ (1 คือความเร็ว 100%)
        GameIsPaused = false;
    }

    void Pause()
    {
        pauseMenuUI.SetActive(true);  // เปิดหน้าต่าง UI
        Time.timeScale = 0f;          // หยุดเวลา (ฟิสิกส์และแอนิเมชันจะหยุดกึก)
        GameIsPaused = true;
    }

    public void Restart()
    {
        // สำคัญมาก! ต้องคืนเวลากลับเป็น 1 ก่อนโหลดฉาก ไม่งั้นฉากใหม่เวลาจะยังหยุดอยู่
        Time.timeScale = 1f;
        GameIsPaused = false;
        
        // โหลดฉากปัจจุบันใหม่
        SceneManager.LoadScene(SceneManager.GetActiveScene().name); 
    }

    public void Options()
    {
        // เดี๋ยวเรามาทำ UI หน้า Option ซ้อนอีกที ตอนนี้ให้มันปริ้นข้อความไปก่อน
        Debug.Log("เปิดหน้าต่าง Options...");
    }
    public void QuitGame()
    {
        StartCoroutine(QuitRoutine());//แทนที่จะสั่งปิดเกมหรือหยุด Play Mode ใน Unity Editor ทันที จะเริ่ม Coroutine เพื่อจัดการลำดับการเล่นเสียงให้เสร็จก่อน
    }

    private System.Collections.IEnumerator QuitRoutine()
    {
        if (uiAudioSource != null && clickSound != null)
        {
            uiAudioSource.PlayOneShot(clickSound); //เพื่อเล่นเสียงคลิกหนึ่งครั้ง
            yield return new WaitForSecondsRealtime(clickSound.length);
            //พื่อรอให้เสียงเล่นจบตามความยาวจริงของไฟล์เสียง โดยอิงเวลาจริง(real-time) ไม่ติดขัดแม้ตอน Pause ที่ Time.timeScale เป็น 0

        }
        else
        {
            yield return new WaitForSecondsRealtime(0.3f);
        }

        Debug.Log("ออกจากเกม!");
        Application.Quit(); // คำสั่งนี้จะทำงานตอน Build เป็นไฟล์ .exe หรือ .apk แล้ว

         // ทริคลับของ Senior: โค้ดชุดนี้จะทำงานแค่ใน Unity Editor เท่านั้น ช่วยให้เราเทสต์ปุ่ม Quit ได้
        #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
        #endif
    }

    
    }
