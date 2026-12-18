using System;
using UnityEngine;

[Serializable]
public struct HouseInventoryEntry
{
    public PlaceableObjectSO placeable;
    [Tooltip("-1 = unlimited")] public int maxCount;
}