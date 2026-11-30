using UnityEngine;
using TMPro;

public class InteractionPromptUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerController playerController;
    [SerializeField] private GameObject promptPanel; // กล่องพื้นหลังข้อความ (ลูกของ Object นี้)
    [SerializeField] private TextMeshProUGUI promptText;

    private void Start()
    {
        if (playerController == null)
        {
            playerController = FindFirstObjectByType<PlayerController>();
        }

        if (promptPanel != null) promptPanel.SetActive(false);
    }

    private void Update()
    {
        // ซ่อนทันทีหากเกมกำลัง Pause, จบด่าน หรือเปิดหน้าต่างกระเป๋าอยู่
        if (PauseMenu.GameIsPaused || playerController == null)
        {
            if (promptPanel != null && promptPanel.activeSelf) promptPanel.SetActive(false);
            return;
        }

        IInteractable target = playerController.CurrentInteractable;
        if (target != null && target.CanInteract())
        {
            if (promptPanel != null && !promptPanel.activeSelf) promptPanel.SetActive(true);
            if (promptText != null) promptText.text = target.GetInteractPrompt();
        }
        else
        {
            if (promptPanel != null && promptPanel.activeSelf) promptPanel.SetActive(false);
        }
    }
}