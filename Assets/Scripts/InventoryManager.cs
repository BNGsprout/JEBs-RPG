using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class InventoryManager : MonoBehaviour
{
    public static InventoryManager Instance { get; private set; }

    [Header("Capacity Settings")]
    [SerializeField] private int maxCapacity = 100;

    [Header("Backpack (Unequipped Storage)")]
    [SerializeField] private List<ItemData> backpackItems = new List<ItemData>();

    [Header("Equipped Loadout Slots")]
    [SerializeField] private ItemData[] equippedAmmo = new ItemData[3];
    [SerializeField] private ItemData[] equippedArtifacts = new ItemData[2];
    [SerializeField] private ItemData[] equippedWeapons = new ItemData[4];
    [SerializeField] private ItemData[] equippedHotbarItems = new ItemData[4];

    public event Action OnInventoryChanged;

    public IReadOnlyList<ItemData> BackpackItems => backpackItems;
    public ItemData[] EquippedAmmo => equippedAmmo;
    public ItemData[] EquippedArtifacts => equippedArtifacts;
    public ItemData[] EquippedWeapons => equippedWeapons;
    public ItemData[] EquippedHotbarItems => equippedHotbarItems;

    public int CurrentUsedSize
    {
        get
        {
            int total = 0;
            foreach (var item in backpackItems)
            {
                if (item != null) total += item.size;
            }
            return total;
        }
    }

    public int RemainingCapacity => maxCapacity - CurrentUsedSize;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    /// <summary>
    /// Attempts to add a picked-up item to the backpack if total size <= 100.
    /// </summary>
    public bool TryAddItemToBackpack(ItemData item)
    {
        if (item == null) return false;

        if (CurrentUsedSize + item.size > maxCapacity)
        {
            Debug.Log($"Cannot pick up {item.itemName}: exceeds capacity ({CurrentUsedSize + item.size}/{maxCapacity}).");
            return false;
        }

        backpackItems.Add(item);
        OnInventoryChanged?.Invoke();
        return true;
    }

    public void RemoveItemFromBackpack(ItemData item)
    {
        if (backpackItems.Remove(item))
        {
            OnInventoryChanged?.Invoke();
        }
    }

    /// <summary>
    /// Moves an item from the backpack into a specific loadout slot, swapping if occupied.
    /// </summary>
    public bool EquipFromBackpack(ItemData item, int targetSlotIndex)
    {
        if (item == null || !backpackItems.Contains(item)) return false;

        ItemData[] targetArray = GetSlotArrayForType(item.itemType);
        if (targetArray == null || targetSlotIndex < 0 || targetSlotIndex >= targetArray.Length)
            return false;

        ItemData previouslyEquipped = targetArray[targetSlotIndex];

        // Swap: remove new item from backpack, return old equipped item to backpack
        backpackItems.Remove(item);
        if (previouslyEquipped != null)
        {
            backpackItems.Add(previouslyEquipped);
        }

        targetArray[targetSlotIndex] = item;
        OnInventoryChanged?.Invoke();
        return true;
    }

    /// <summary>
    /// Unequips an item back into the backpack if capacity allows.
    /// </summary>
    public bool UnequipToBackpack(ItemData.ItemType category, int slotIndex)
    {
        ItemData[] targetArray = GetSlotArrayForType(category);
        if (targetArray == null || slotIndex < 0 || slotIndex >= targetArray.Length)
            return false;

        ItemData itemToUnequip = targetArray[slotIndex];
        if (itemToUnequip == null) return false;

        if (CurrentUsedSize + itemToUnequip.size > maxCapacity)
        {
            Debug.Log("Not enough backpack space to unequip this item!");
            return false;
        }

        targetArray[slotIndex] = null;
        backpackItems.Add(itemToUnequip);
        OnInventoryChanged?.Invoke();
        return true;
    }

    private ItemData[] GetSlotArrayForType(ItemData.ItemType type)
    {
        switch (type)
        {
            case ItemData.ItemType.Ammo: return equippedAmmo;
            case ItemData.ItemType.Artifact: return equippedArtifacts;
            case ItemData.ItemType.Weapon: return equippedWeapons;
            case ItemData.ItemType.Consumable:
            case ItemData.ItemType.Item:
            case ItemData.ItemType.Other:
                return equippedHotbarItems;
            default:
                return null;
        }
    }
}
