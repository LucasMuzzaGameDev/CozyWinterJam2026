using UnityEngine;

/// <summary>
/// Single click placement on a surface: aligned to the normal, rotated in 90° steps,
/// with the overlap and full contact checks.
/// </summary>
public class SurfacePlacementMode : PlacementMode
{
    private PlaceableGhost ghost;
    private bool canPlace;

    public SurfacePlacementMode(PlaceableObjectSO data, PlacementContext context) : base(data, context) { }

    public override bool Begin()
    {
        if (data.GhostObjectPrefab == null)
        {
            context.Warn($"{data.name} has no ghost prefab assigned!");
            return false;
        }

        var instance = Object.Instantiate(data.GhostObjectPrefab);
        ghost = instance.GetComponent<PlaceableGhost>();

        if (ghost == null)
        {
            context.Warn($"{data.name}'s ghost prefab has no PlaceableGhost component on its root!");
            Object.Destroy(instance);
            return false;
        }

        ghost.VisualLocalRotation = context.LastVisualRotation;
        ghost.gameObject.SetActive(false); // shown once the cursor hits a surface
        return true;
    }

    public override void Tick(Vector2 screenPosition)
    {
        if (ghost == null) return;

        if (!context.TryRaycast(screenPosition, out RaycastHit hit))
        {
            ghost.gameObject.SetActive(false);
            canPlace = false;
            return;
        }

        ghost.gameObject.SetActive(true);
        ghost.transform.SetPositionAndRotation(hit.point, context.GetSurfaceAlignment(hit.normal));

        // Validation: the ghost always follows the cursor, only the color changes
        float slopeAngle = Vector3.Angle(hit.normal, Vector3.up);
        bool layerOk = (data.ObjectPlaceableLayers.value & (1 << hit.collider.gameObject.layer)) != 0;
        bool slopeOk = data.AcceptsSlope(slopeAngle);

        bool spaceOk = false;
        if (layerOk && slopeOk)
        {
            // 1. nothing may overlap the footprint
            spaceOk = ghost.CheckSpace(context.BlockMask);

            // 2. the WHOLE base must touch a placeable surface (floors, roofs and walls alike)
            if (spaceOk && data.NeedsSupport)
                spaceOk = ghost.HasFullContact(data.ObjectPlaceableLayers);
        }

        canPlace = layerOk && slopeOk && spaceOk;
        ghost.SetValid(canPlace);
    }

    public override void Rotate()
    {
        if (ghost == null || !data.CanRotate) return;

        ghost.Rotate90(1);
        context.LastVisualRotation = ghost.VisualLocalRotation;
    }

    public override bool Confirm()
    {
        if (ghost == null) return false;

        if (context.LogOverlapsOnClick)
            ghost.DebugOverlaps(context.BlockMask);

        if (!canPlace) return false;

        // Root rotation (aligned to surface) combined with the 90° child rotation
        Quaternion rot = ghost.transform.rotation * ghost.VisualLocalRotation;
        Object.Instantiate(data.ObjectPrefab, ghost.transform.position, rot);
        return true;
    }

    public override void End()
    {
        if (ghost != null) Object.Destroy(ghost.gameObject);
        ghost = null;
        canPlace = false;
    }
}