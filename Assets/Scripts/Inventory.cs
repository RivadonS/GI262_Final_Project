using System;
using System.Collections.Generic;
using UnityEngine;

public class Inventory : MonoBehaviour
{
    [SerializeField] private List<Item> items = new List<Item>();

    public IReadOnlyList<Item> Items => items;
    public event Action OnInventoryChanged;

    private PlayerStats playerStats;

    private void Awake()
    {
        playerStats = GetComponent<PlayerStats>();
    }

    public void AddItem(Item item)
    {
        if (item == null) return;

        Item runtimeItem = Instantiate(item);
        runtimeItem.Initialize(playerStats, this);

        items.Add(runtimeItem);
        Debug.Log($"Get Item [{runtimeItem.ItemName}]!");

        if (runtimeItem is WeaponItem weapon)
        {
            weapon.Use();
        }

        NotifyChanged();
    }

    public void RemoveItem(Item item)
    {
        if (item == null || !items.Contains(item)) return;

        if (playerStats != null && playerStats.EquippedWeapon == item)
        {
            playerStats.UnequipWeapon();
        }

        items.Remove(item);
        Destroy(item);
        NotifyChanged();
    }

    public void NotifyChanged()
    {
        OnInventoryChanged?.Invoke();
    }

    public KeyItem FindKeyForTarget(int targetID)
    {
        foreach (Item item in items)
        {
            if (item is KeyItem key && key.UnlockTargetID == targetID)
            {
                return key;
            }
        }
        return null;
    }
}