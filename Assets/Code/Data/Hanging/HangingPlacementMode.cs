using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Two point placement: click the first anchor, then the second one.
/// The cord sags between them, must respect the min/max length and must not pass through anything.
/// </summary>
public class HangingPlacementMode : PlacementMode
{
    private enum Stage { PickFirst, PickSecond }

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor"); // URP Lit
    private static readonly Color ValidTint = new Color(0.4f, 1f, 0.5f, 0.6f);
    private static readonly Color InvalidTint = new Color(1f, 0.3f, 0.3f, 0.6f);

    private readonly HangingPlaceableSO hanging;
    private readonly List<Vector3> curve = new List<Vector3>();
    private readonly MaterialPropertyBlock tintBlock = new MaterialPropertyBlock();

    private Stage stage = Stage.PickFirst;

    private HangingLine cordGhost;
    private GameObject cursorMarker;       // follows the cursor
    private Renderer[] cursorMarkerRenderers;
    private GameObject firstMarker;        // stays on the first anchor

    private Vector3 firstAnchor;           // already pushed off its surface
    private Vector3 hoveredAnchor;
    private bool anchorValid;
    private bool cordValid;
    private string failReason = "";

    public HangingPlacementMode(HangingPlaceableSO data, PlacementContext context) : base(data, context)
    {
        hanging = data;
    }

    public override bool Begin()
    {
        if (data.GhostObjectPrefab == null)
        {
            context.Warn($"{data.name} has no ghost prefab assigned!");
            return false;
        }

        var cordInstance = Object.Instantiate(data.GhostObjectPrefab);
        cordGhost = cordInstance.GetComponent<HangingLine>();

        if (cordGhost == null)
        {
            context.Warn($"{data.name}'s ghost prefab has no HangingLine component on its root!");
            Object.Destroy(cordInstance);
            return false;
        }

        cordInstance.SetActive(false);

        if (hanging.AnchorMarkerPrefab != null)
        {
            cursorMarker = Object.Instantiate(hanging.AnchorMarkerPrefab);
            cursorMarkerRenderers = cursorMarker.GetComponentsInChildren<Renderer>();
            cursorMarker.SetActive(false);
        }

        return true;
    }

    public override void Tick(Vector2 screenPosition)
    {
        if (cordGhost == null) return;

        if (!context.TryRaycast(screenPosition, out RaycastHit hit))
        {
            if (cursorMarker != null) cursorMarker.SetActive(false);
            cordGhost.gameObject.SetActive(false);
            anchorValid = false;
            cordValid = false;
            return;
        }

        // Is this a surface the cord may be attached to?
        float slopeAngle = Vector3.Angle(hit.normal, Vector3.up);
        bool layerOk = (data.ObjectPlaceableLayers.value & (1 << hit.collider.gameObject.layer)) != 0;
        anchorValid = layerOk && data.AcceptsSlope(slopeAngle);

        hoveredAnchor = hit.point + hit.normal * hanging.AnchorOffset;

        if (cursorMarker != null)
        {
            cursorMarker.SetActive(true);
            cursorMarker.transform.SetPositionAndRotation(hit.point, context.GetSurfaceAlignment(hit.normal));
            Tint(cursorMarkerRenderers, anchorValid);
        }

        if (stage == Stage.PickFirst)
        {
            cordGhost.gameObject.SetActive(false);
            return;
        }

        // Second anchor: preview the whole cord
        bool curveOk = EvaluateCord(firstAnchor, hoveredAnchor);
        cordValid = anchorValid && curveOk;

        if (!anchorValid)
            failReason = "that surface can't hold this object";

        cordGhost.gameObject.SetActive(true);
        cordGhost.Build(curve);
        cordGhost.SetValid(cordValid);
    }

    public override void Rotate() { /* nothing to rotate for a cord */ }

    public override bool Confirm()
    {
        if (cordGhost == null) return false;

        if (stage == Stage.PickFirst)
        {
            if (!anchorValid) return false;

            firstAnchor = hoveredAnchor;
            stage = Stage.PickSecond;

            if (hanging.AnchorMarkerPrefab != null && cursorMarker != null)
            {
                firstMarker = Object.Instantiate(hanging.AnchorMarkerPrefab,
                                                 cursorMarker.transform.position,
                                                 cursorMarker.transform.rotation);
            }

            context.Log("First anchor set, pick the second one.");
            return false; // not finished yet
        }

        if (!cordValid)
        {
            context.Log($"Cord rejected: {failReason}");
            return false;
        }

        var instance = Object.Instantiate(data.ObjectPrefab);
        var line = instance.GetComponent<HangingLine>();

        if (line == null)
        {
            context.Warn($"{data.name}'s object prefab has no HangingLine component on its root!");
            Object.Destroy(instance);
            return false;
        }

        line.Build(curve);
        context.Log($"Placed cord: {line.Length:F2} m, {line.BulbCount} bulbs");
        return true;
    }

    public override bool StepBack()
    {
        if (stage != Stage.PickSecond) return false;

        stage = Stage.PickFirst;
        cordValid = false;

        if (firstMarker != null) Object.Destroy(firstMarker);
        firstMarker = null;
        if (cordGhost != null) cordGhost.gameObject.SetActive(false);

        return true; // stays active, the player is picking the first anchor again
    }

    public override void End()
    {
        if (cordGhost != null) Object.Destroy(cordGhost.gameObject);
        if (cursorMarker != null) Object.Destroy(cursorMarker);
        if (firstMarker != null) Object.Destroy(firstMarker);

        cordGhost = null;
        cursorMarker = null;
        firstMarker = null;
    }

    /// Builds the sagging curve between a and b and validates it. Always fills 'curve' so it can be previewed.
    private bool EvaluateCord(Vector3 a, Vector3 b)
    {
        curve.Clear();

        float distance = Vector3.Distance(a, b);
        float sag = distance * hanging.SagFactor;
        int segments = hanging.CurveSegments;

        for (int i = 0; i <= segments; i++)
        {
            float t = i / (float)segments;
            Vector3 p = Vector3.Lerp(a, b, t);
            p += Vector3.down * (sag * 4f * t * (1f - t));   // parabola, deepest in the middle
            curve.Add(p);
        }

        float length = 0f;
        for (int i = 1; i < curve.Count; i++)
            length += Vector3.Distance(curve[i - 1], curve[i]);

        if (length < hanging.MinLength)
        {
            failReason = $"too short ({length:F2} m, min {hanging.MinLength:F2} m)";
            return false;
        }

        if (length > hanging.MaxLength)
        {
            failReason = $"too long ({length:F2} m, max {hanging.MaxLength:F2} m)";
            return false;
        }

        // The cord must not pass through anything
        for (int i = 1; i < curve.Count; i++)
        {
            if (Physics.Linecast(curve[i - 1], curve[i], out RaycastHit blocked,
                                 context.BlockMask, QueryTriggerInteraction.Ignore))
            {
                failReason = $"blocked by {blocked.collider.name}";
                return false;
            }
        }

        failReason = "";
        return true;
    }

    private void Tint(Renderer[] renderers, bool valid)
    {
        tintBlock.SetColor(BaseColorId, valid ? ValidTint : InvalidTint);
        foreach (var r in renderers)
            if (r != null) r.SetPropertyBlock(tintBlock);
    }
}