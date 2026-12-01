using UnityEngine;
using TMPro;

public class InteractionPromptUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerInteractor playerInteractor;
    [SerializeField] private GameObject promptPanel;
    [SerializeField] private TextMeshProUGUI promptText;

    private void Start()
    {
        if (playerInteractor == null)
        {
            playerInteractor = FindFirstObjectByType<PlayerInteractor>();
        }

        if (promptPanel != null) promptPanel.SetActive(false);
    }

    private void Update()
    {
        if (PauseMenu.GameIsPaused || playerInteractor == null)
        {
            if (promptPanel != null && promptPanel.activeSelf) promptPanel.SetActive(false);
            return;
        }

        IInteractable target = playerInteractor.CurrentInteractable;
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