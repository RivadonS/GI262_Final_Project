using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class InventoryUI : MonoBehaviour
{
    public static InventoryUI Instance { get; private set; }
    public static bool IsInventoryOpen { get; private set; } = false;

    [Header("UI References")]
    [SerializeField] private GameObject inventoryPanel; // Panel หน้าต่างกระเป๋า (ซ่อนไว้ตอนเริ่มเกม)
    [SerializeField] private Transform slotsContainer;  // Content ของ ScrollView หรือ Panel ที่มี LayoutGroup
    [SerializeField] private InventorySlotUI slotPrefab;

    [Header("Player Stats Display (Optional)")]
    [SerializeField] private TextMeshProUGUI statsSummaryText;

    [Header("Input")]
    public InputAction toggleInventoryAction; // ผูกปุ่ม I หรือ Tab ใน Inspector

    private Inventory playerInventory;
    private PlayerStats playerStats;

    private void Awake()
    {
        Instance = this;
        IsInventoryOpen = false;
    }

    private void OnEnable()
    {
        toggleInventoryAction.Enable();
    }

    private void OnDisable()
    {
        toggleInventoryAction.Disable();
        if (playerInventory != null)
        {
            playerInventory.OnInventoryChanged -= RefreshUI;
        }
    }

    private void Start()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            playerInventory = playerObj.GetComponent<Inventory>();
            playerStats = playerObj.GetComponent<PlayerStats>();

            if (playerInventory != null)
            {
                playerInventory.OnInventoryChanged += RefreshUI;
            }
        }

        if (inventoryPanel != null) inventoryPanel.SetActive(false);
    }

    private void Update()
    {
        if (toggleInventoryAction.WasPressedThisFrame())
        {
            if (IsInventoryOpen)
            {
                CloseInventory();
            }
            else
            {
                // ห้ามเปิดกระเป๋าหากเกมกำลังเปิด PauseMenuUI หรือ EndGameUI อยู่
                if (!PauseMenu.GameIsPaused)
                {
                    OpenInventory();
                }
            }
        }
    }

    public void OpenInventory()
    {
        if (inventoryPanel == null) return;

        inventoryPanel.SetActive(true);
        IsInventoryOpen = true;
        Time.timeScale = 0f;
        PauseMenu.GameIsPaused = true;

        RefreshUI();
    }

    public void CloseInventory()
    {
        if (inventoryPanel == null) return;

        inventoryPanel.SetActive(false);
        IsInventoryOpen = false;
        Time.timeScale = 1f;
        PauseMenu.GameIsPaused = false;
    }

    public void RefreshUI()
    {
        if (playerInventory == null || slotsContainer == null || slotPrefab == null) return;

        // ล้างช่องไอเทมเก่าออกก่อนสร้างใหม่
        foreach (Transform child in slotsContainer)
        {
            Destroy(child.gameObject);
        }

        // สร้างช่องไอเทมตามรายการที่มีในกระเป๋า
        foreach (Item item in playerInventory.Items)
        {
            InventorySlotUI slot = Instantiate(slotPrefab, slotsContainer);
            slot.Setup(item, playerInventory, playerStats);
        }

        // อัปเดตตัวเลข Stat ปัจจุบันของตัวละครให้เห็นสดๆ ตอนสวมใส่หรืออัปเกรดอาวุธ
        if (statsSummaryText != null && playerStats != null)
        {
            statsSummaryText.text =
                $"Lv.{playerStats.currentLevel}  |  " +
                $"HP: {playerStats.currentHealth:0}/{playerStats.GetMaxHealth():0}  |  " +
                $"STR: {playerStats.GetAttackDamage():0}  |  " +
                $"DEF: {playerStats.GetDefense():0}  |  " +
                $"STA: {playerStats.GetMaxStamina():0}";
        }
    }
}