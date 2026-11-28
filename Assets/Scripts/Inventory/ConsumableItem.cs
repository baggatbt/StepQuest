using UnityEngine;

[CreateAssetMenu(fileName = "New ConsumableItem", menuName = "Inventory/Consumable Item")]
public class ConsumableItem : Item
{
    public int healthRecoveryAmount;
    public int energyRecoveryAmount;
    public bool expeditionOnly;

    public void Consume(Companion companion)
    {
        if (expeditionOnly || companion == null || quantity <= 0 || itemType != ItemType.Consumable) return;
        companion.RecoverHealth(healthRecoveryAmount);
        GameManager.Instance.RemoveItem(itemID, 1);
    }
}

