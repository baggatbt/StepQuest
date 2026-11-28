using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Handles equipping / unequipping through the UI.
/// Talks directly to CharacterData instead of Companion.
/// </summary>
public class EquipmentManager : MonoBehaviour
{
    [Header("UI slot images")]
    public Image helmSlotImage;
    public Image chestSlotImage;
    public Image weaponSlotImage;
    public Image footSlotImage;

    // Shortcut to whichever CharacterData the UI is showing
    private CharacterData Current => GameManager.Instance?.currentCompanionData;

    public static event System.Action<CharacterData> OnEquipmentChanged;
    internal static void NotifyChanged(CharacterData hero) => OnEquipmentChanged?.Invoke(hero);

    private void Start()
    {
        if (!helmSlotImage) Debug.LogError("HelmSlotImage reference missing.");
        if (!chestSlotImage) Debug.LogError("ChestSlotImage reference missing.");
        if (!weaponSlotImage) Debug.LogError("WeaponSlotImage reference missing.");
        if (!footSlotImage) Debug.LogError("FootSlotImage reference missing.");

        UpdateUI();
    }

    public void Equip(Equipment equipment) => TryEquip(equipment);

    public bool TryEquip(Equipment equipment)
    {
        var game = GameManager.Instance;
        var hero = Current;
        if (game == null || hero == null || equipment == null || StepQuest.Adventure.HuntProgress.HasPendingReward ||
            StepQuest.Adventure.DungeonProgress.InBattle || StepQuest.Adventure.AdventureProgress.InStandaloneBattle) return false;

        int index = game.itemList.IndexOf(equipment);
        if (index < 0 && !string.IsNullOrEmpty(equipment.uniqueInstanceId))
        {
            index = game.itemList.FindIndex(item => item is Equipment gear &&
                gear.uniqueInstanceId == equipment.uniqueInstanceId);
        }
        if (index < 0) return false;

        var selected = (Equipment)game.itemList[index];
        var previous = hero.GetEquipped(selected.equipmentType);
        bool saved = game.CommitGearChange(0, () =>
        {
            hero.EquipItem(selected);
            if (previous == null) game.itemList.RemoveAt(index);
            else game.itemList[index] = previous;
        }, hero);
        if (saved) UpdateUI();
        return saved;
    }

    public void Unequip(EquipmentType slot) => TryUnequip(Current, slot);

    public bool TryUnequip(CharacterData hero, EquipmentType slot)
    {
        var game = GameManager.Instance;
        if (game == null || hero == null || game.itemList.Count >= game.maxInventorySlots
            || StepQuest.Adventure.HuntProgress.HasPendingReward || StepQuest.Adventure.DungeonProgress.InBattle ||
            StepQuest.Adventure.AdventureProgress.InStandaloneBattle) return false;

        var item = hero.GetEquipped(slot);
        if (item == null) return false;
        bool saved = game.CommitGearChange(0, () =>
        {
            hero.UnequipItem(slot);
            game.itemList.Add(item);
        }, hero);
        if (saved) UpdateUI();
        return saved;
    }

    private void UpdateUI()
    {
        if (Current == null)
        {
            ClearAllSlots();
            return;
        }

        SetSlotImage(helmSlotImage, EquipmentType.Helm);
        SetSlotImage(chestSlotImage, EquipmentType.Chest);
        SetSlotImage(weaponSlotImage, EquipmentType.Hand);
        SetSlotImage(footSlotImage, EquipmentType.Foot);
    }

    private void SetSlotImage(Image img, EquipmentType slot)
    {
        if (img == null)
            return;

        Equipment eq = Current.GetEquipped(slot);

        if (eq != null)
        {
            img.sprite = eq.itemIcon;
            img.color = Color.white;
        }
        else
        {
            img.sprite = null;
            img.color = Color.clear;
        }
    }

    private void ClearAllSlots()
    {
        foreach (var img in new[] { helmSlotImage, chestSlotImage, weaponSlotImage, footSlotImage })
        {
            if (img == null)
                continue;

            img.sprite = null;
            img.color = Color.clear;
        }
    }
}
