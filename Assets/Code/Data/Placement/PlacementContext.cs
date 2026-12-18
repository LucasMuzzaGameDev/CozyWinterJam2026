using UnityEngine;

/// <summary>
/// Shared settings and helpers handed to every placement mode by the PlacementController.
/// </summary>
public class PlacementContext
{
    public Camera Camera;
    public LayerMask PlaceableLayerMask;
    public LayerMask BlockMask;
    public float WallAngle = 60f;

    public bool ShowDebugLogs;
    public bool LogOverlapsOnClick;
    public MonoBehaviour Host;   // used as the context object for log messages

    /// Remembered 90° rotation, shared between objects so the next one starts the same way.
    public Quaternion LastVisualRotation = Quaternion.identity;

    public bool TryRaycast(Vector2 screenPosition, out RaycastHit hit)
    {
        Ray ray = Camera.ScreenPointToRay(screenPosition);
        return Physics.Raycast(ray, out hit, 200f, PlaceableLayerMask, QueryTriggerInteraction.Ignore);
    }

    /// Up = surface normal. On floors forward = world forward, on walls forward = world up (things hang upright).
    public Quaternion GetSurfaceAlignment(Vector3 normal)
    {
        float slope = Vector3.Angle(normal, Vector3.up);
        Vector3 reference = slope > WallAngle ? Vector3.up : Vector3.forward;

        Vector3 fwd = Vector3.ProjectOnPlane(reference, normal);
        if (fwd.sqrMagnitude < 0.001f)
            fwd = Vector3.ProjectOnPlane(Vector3.right, normal);

        return Quaternion.LookRotation(fwd.normalized, normal);
    }

    public void Log(string message) => Logger.Debug(ShowDebugLogs, "Placement", message);
    public void Warn(string message) => Logger.Warning(ShowDebugLogs, "Placement", message, Host);
}