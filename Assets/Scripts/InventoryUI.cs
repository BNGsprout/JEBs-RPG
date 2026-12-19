using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using TMPro;

public class InventoryUI : MonoBehaviour
{
    [Header("Panel & Input")]
    [SerializeField] private GameObject inventoryPanel;
    [SerializeField] private InputActionReference inventoryToggleAction;

    [Header("Capacity Display")]
    [SerializeField] private TextMeshProUGUI capacityText;

    [Header("Backpack Grid (Right Side)")]
    [SerializeField] private Transform backpackGridContainer;
    [SerializeField] private GameObject backpackSlotPrefab;

    [Header("Equipped Loadout Buttons (Left Side)")]
    [SerializeField] private Button[] ammoSlotButtons;      // Assign 3 buttons
    [SerializeField] private Image[] ammoSlotIcons;         // Assign 3 icon Images
    [SerializeField] private Button[] artifactSlotButtons;  // Assign 2 buttons
    [SerializeField] private Image[] artifactSlotIcons;     // Assign 2 icon Images
    [SerializeField] private Button[] weaponSlotButtons;    // Assign 4 buttons
    [SerializeField] private Image[] weaponSlotIcons;       // Assign 4 icon Images
    [SerializeField] private Button[] hotbarSlotButtons;    // Assign 4 buttons
    [SerializeField] private Image[] hotbarSlotIcons;       // Assign 4 icon Images

    [SerializeField] private Sprite emptySlotSprite;

    private readonly List<GameObject> spawnedBackpackSlots = new List<GameObject>();

    private void OnEnable()
    {
        if (inventoryToggleAction != null && inventoryToggleAction.action != null)
        {
            inventoryToggleAction.action.Enable();
            inventoryToggleAction.action.performed += OnToggleInventory;
        }
    }

    private void OnDisable()
    {
        if (inventoryToggleAction != null && inventoryToggleAction.action != null)
        {
            inventoryToggleAction.action.performed -= OnToggleInventory;
        }
    }

    private void Start()
    {
        SetupLoadoutButtonListeners();

        if (InventoryManager.Instance != null)
        {
            InventoryManager.Instance.OnInventoryChanged += RefreshUI;
        }

        RefreshUI();
        inventoryPanel.SetActive(false);
    }

    private void OnDestroy()
    {
        if (InventoryManager.Instance != null)
        {
            InventoryManager.Instance.OnInventoryChanged -= RefreshUI;
        }
    }

    private void OnToggleInventory(InputAction.CallbackContext context)
    {
        bool newState = !inventoryPanel.activeSelf;
        inventoryPanel.SetActive(newState);

        if (newState)
        {
            RefreshUI();
            SelectFirstAvailableButton();
        }
        else if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }

    private void SelectFirstAvailableButton()
    {
        if (EventSystem.current == null) return;

        // Focus the first backpack item if any exist; otherwise focus the first loadout slot
        if (spawnedBackpackSlots.Count > 0)
        {
            EventSystem.current.SetSelectedGameObject(spawnedBackpackSlots[0]);
        }
        else if (ammoSlotButtons != null && ammoSlotButtons.Length > 0 && ammoSlotButtons[0] != null)
        {
            EventSystem.current.SetSelectedGameObject(ammoSlotButtons[0].gameObject);
        }
    }

    private void SetupLoadoutButtonListeners()
    {
        for (int i = 0; i < ammoSlotButtons.Length; i++)
        {
            int index = i;
            ammoSlotButtons[i].onClick.AddListener(() =>
                InventoryManager.Instance.UnequipToBackpack(ItemData.ItemType.Ammo, index));
        }

        for (int i = 0; i < artifactSlotButtons.Length; i++)
        {
            int index = i;
            artifactSlotButtons[i].onClick.AddListener(() =>
                InventoryManager.Instance.UnequipToBackpack(ItemData.ItemType.Artifact, index));
        }

        for (int i = 0; i < weaponSlotButtons.Length; i++)
        {
            int index = i;
            weaponSlotButtons[i].onClick.AddListener(() =>
                InventoryManager.Instance.UnequipToBackpack(ItemData.ItemType.Weapon, index));
        }

        for (int i = 0; i < hotbarSlotButtons.Length; i++)
        {
            int index = i;
            hotbarSlotButtons[i].onClick.AddListener(() =>
                InventoryManager.Instance.UnequipToBackpack(ItemData.ItemType.Item, index));
        }
    }

    public void RefreshUI()
    {
        if (InventoryManager.Instance == null) return;

        // 1. Update Capacity Meter
        if (capacityText != null)
        {
            capacityText.text = $"Capacity: {InventoryManager.Instance.CurrentUsedSize} / 100";
        }

        // 2. Refresh Left-Side Loadout Icons
        UpdateSlotIcons(InventoryManager.Instance.EquippedAmmo, ammoSlotIcons);
        UpdateSlotIcons(InventoryManager.Instance.EquippedArtifacts, artifactSlotIcons);
        UpdateSlotIcons(InventoryManager.Instance.EquippedWeapons, weaponSlotIcons);
        UpdateSlotIcons(InventoryManager.Instance.EquippedHotbarItems, hotbarSlotIcons);

        // 3. Rebuild Right-Side Backpack Grid
        GameObject previouslySelected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        bool wasSelectingBackpack = previouslySelected != null && spawnedBackpackSlots.Contains(previouslySelected);

        foreach (GameObject slot in spawnedBackpackSlots)
        {
            Destroy(slot);
        }
        spawnedBackpackSlots.Clear();

        foreach (ItemData item in InventoryManager.Instance.BackpackItems)
        {
            if (item == null) continue;

            GameObject slotObj = Instantiate(backpackSlotPrefab, backpackGridContainer);
            spawnedBackpackSlots.Add(slotObj);

            // Set Icon & Size Label on the Prefab
            Image iconImage = slotObj.transform.Find("Icon")?.GetComponent<Image>();
            if (iconImage != null) iconImage.sprite = item.icon;

            TextMeshProUGUI sizeLabel = slotObj.transform.Find("SizeText")?.GetComponent<TextMeshProUGUI>();
            if (sizeLabel != null) sizeLabel.text = item.size.ToString();

            // Equip into first open slot (or slot 0) when clicked/submitted
            Button btn = slotObj.GetComponent<Button>();
            if (btn != null)
            {
                ItemData capturedItem = item;
                btn.onClick.AddListener(() => EquipItemToFirstAvailableSlot(capturedItem));
            }
        }

        // Keep gamepad selection alive if the previously highlighted backpack button was destroyed on refresh
        if (wasSelectingBackpack && inventoryPanel.activeSelf)
        {
            SelectFirstAvailableButton();
        }
    }

    private void UpdateSlotIcons(ItemData[] items, Image[] icons)
    {
        for (int i = 0; i < icons.Length; i++)
        {
            if (i < items.Length && items[i] != null)
            {
                icons[i].sprite = items[i].icon;
                icons[i].color = Color.white;
            }
            else
            {
                icons[i].sprite = emptySlotSprite;
                icons[i].color = emptySlotSprite != null ? Color.white : new Color(1, 1, 1, 0.2f);
            }
        }
    }

    private void EquipItemToFirstAvailableSlot(ItemData item)
    {
        ItemData[] targetArray = GetTargetArray(item.itemType);
        if (targetArray == null) return;

        int targetIndex = 0;
        for (int i = 0; i < targetArray.Length; i++)
        {
            if (targetArray[i] == null)
            {
                targetIndex = i;
                break;
            }
        }

        InventoryManager.Instance.EquipFromBackpack(item, targetIndex);
    }

    private ItemData[] GetTargetArray(ItemData.ItemType type)
    {
        switch (type)
        {
            case ItemData.ItemType.Ammo: return InventoryManager.Instance.EquippedAmmo;
            case ItemData.ItemType.Artifact: return InventoryManager.Instance.EquippedArtifacts;
            case ItemData.ItemType.Weapon: return InventoryManager.Instance.EquippedWeapons;
            default: return InventoryManager.Instance.EquippedHotbarItems;
        }
    }
}
