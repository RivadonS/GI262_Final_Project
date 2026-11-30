using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class InventorySlotUI : MonoBehaviour
{
    [Header("UI Elements")]
    [SerializeField] private Image iconImage;
    [SerializeField] private TextMeshProUGUI itemNameText;
    [SerializeField] private TextMeshProUGUI detailText;
    [SerializeField] private Button useButton;
    [SerializeField] private TextMeshProUGUI useButtonText;
    [SerializeField] private Button upgradeButton;

    private Item currentItem;
    private Inventory ownerInventory;

    public void Setup(Item item, Inventory inventory, PlayerStats playerStats)
    {
        currentItem = item;
        ownerInventory = inventory;

        if (iconImage != null)
        {
            iconImage.sprite = item.Icon;
            iconImage.enabled = (item.Icon != null);
        }

        if (itemNameText != null)
        {
            itemNameText.text = item.ItemName;
        }

        // แยกการแสดงผลระหว่างอาวุธ (WeaponItem) และกุญแจ (KeyItem)
        if (item is WeaponItem weapon)
        {
            bool isEquipped = (playerStats != null && playerStats.EquippedWeapon == weapon);

            if (detailText != null)
            {
                string equippedTag = isEquipped ? " <color=#4CAF50>[Equip]</color>" : "";
                detailText.text = $"Lv.{weapon.UpgradeLevel} | ATK +{weapon.AttackDamage} (Req Lv.{weapon.RequiredLevel}){equippedTag}";
            }

            if (useButton != null)
            {
                useButton.gameObject.SetActive(true);
                useButton.interactable = !isEquipped;
                if (useButtonText != null) useButtonText.text = isEquipped ? "Equipped" : "Equip";
            }

            if (upgradeButton != null)
            {
                upgradeButton.gameObject.SetActive(true);
            }
        }
        else if (item is KeyItem key)
        {
            if (detailText != null)
            {
                detailText.text = $"Unlock: {key.UnlockTargetID}";
            }

            // กุญแจเอาไว้ใช้หน้าประตู/หีบ จึงซ่อนปุ่มกดใช้และอัปเกรดในกระเป๋า
            if (useButton != null) useButton.gameObject.SetActive(false);
            if (upgradeButton != null) upgradeButton.gameObject.SetActive(false);
        }
        else
        {
            if (detailText != null) detailText.text = $"Req Lv.{item.RequiredLevel}";
            if (useButton != null)
            {
                useButton.gameObject.SetActive(true);
                useButton.interactable = true;
                if (useButtonText != null) useButtonText.text = "Use";
            }
            if (upgradeButton != null) upgradeButton.gameObject.SetActive(false);
        }

        // ผูกคำสั่งปุ่มกด
        if (useButton != null)
        {
            useButton.onClick.RemoveAllListeners();
            useButton.onClick.AddListener(OnClickUse);
        }

        if (upgradeButton != null)
        {
            upgradeButton.onClick.RemoveAllListeners();
            upgradeButton.onClick.AddListener(OnClickUpgrade);
        }
    }

    private void OnClickUse()
    {
        if (currentItem == null) return;
        currentItem.Use();
        if (ownerInventory != null) ownerInventory.NotifyChanged();
    }

    private void OnClickUpgrade()
    {
        if (currentItem is WeaponItem weapon)
        {
            weapon.Upgrade();
            if (ownerInventory != null) ownerInventory.NotifyChanged();
        }
    }
}