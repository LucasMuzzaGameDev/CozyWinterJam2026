using UnityEngine;

/*
    This Scriptable Object defines the whole data layer related to the placements of the objects
    in the house itself, meaning, this is used to determine the amount of objects a specific 
    house will contain so the player can customize it.
*/
[CreateAssetMenu(menuName = "Game/House", fileName = "House_")]
public class HouseDataSO : ScriptableObject
{
    [Header("Identity")]
    public string displayName;
    public Sprite thumbnail;

    [Header("Spawn")]
    public GameObject housePrefab;
    [Tooltip("Index of the slot in the scene where this house pops up")]
    public int slotIndex;

    [Header("Available objects")]
    public HouseInventoryEntry[] inventory;

    [Header("Goals")]
    public int santaThreshold = 100;
    public HouseRequiredEntry[] requiredObjects;   // full-completion bonus

    [Header("Rewards")]
    public PlaceableObjectSO[] unlockedOnCompletion;

#if UNITY_EDITOR
    private void OnValidate()
    {
        // Every required object must exist in the inventory with enough count
        foreach (var req in requiredObjects)
        {
            bool found = false;
            foreach (var inv in inventory)
            {
                if (inv.placeable != req.placeable) continue;
                found = true;
                if (inv.maxCount != -1 && inv.maxCount < req.minCount)
                    Debug.LogWarning($"{name}: required {req.placeable.name} x{req.minCount} but inventory only allows {inv.maxCount}", this);
            }
            if (!found && req.placeable != null)
                Debug.LogWarning($"{name}: required {req.placeable.name} is not in the inventory", this);
        }
    }
#endif
}