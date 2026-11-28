using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "New MaterialItem", menuName = "Inventory/Material Item")]
public class MaterialItem : Item
{
    [Min(0)] public int sellGoldPerUnit = 1;
}

