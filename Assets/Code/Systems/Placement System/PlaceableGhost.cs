using System.Collections.Generic;
using UnityEngine;

public class PlaceableGhost : MonoBehaviour
{
    [SerializeField] private Transform visual;        // child that holds the 90° rotation
    [SerializeField] private BoxCollider proxy;       // on the visual child; local Y = away from the surface
    [SerializeField] private Color validColor = new Color(0.4f, 1f, 0.5f, 0.5f);
    [SerializeField] private Color invalidColor = new Color(1f, 0.3f, 0.3f, 0.5f);

    [Header("Space check tuning")]
    [Tooltip("Lifts the test box off the surface it sits on, so its own surface doesn't count as an overlap")]
    [SerializeField] private float surfaceLift = 0.02f;
    [Tooltip("Tiny shrink on the sides only, so flush neighbours don't count as overlap")]
    [SerializeField] private float sideTolerance = 0.005f;

    [Header("Full contact check (whole base must touch a placeable surface)")]
    [Tooltip("Sample points per axis across the base. 4 = 16 rays. Raise it for large objects.")]
    [SerializeField, Min(2)] private int supportSamplesPerAxis = 4;
    [Tooltip("How far the surface may be from the base and still count as touching (metres)")]
    [SerializeField] private float supportTolerance = 0.05f;
    [Tooltip("Max angle between a sample's surface normal and the centre surface normal. Stops an object straddling two different surfaces.")]
    [SerializeField] private float supportNormalTolerance = 15f;
    [Tooltip("Samples at the very edge are pulled in by this much (metres)")]
    [SerializeField] private float supportInset = 0.01f;

    [Header("Debug")]
    [SerializeField] private bool drawGizmo = true;
    [SerializeField] private bool logRotation = true;

    private Renderer[] renderers;
    private MaterialPropertyBlock block;
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor"); // URP Lit
    private const float MinHalf = 0.005f;
    private const float RayStartHeight = 0.1f;

    // last contact samples, only used to draw the gizmo
    private readonly List<Vector3> samplePoints = new List<Vector3>();
    private readonly List<bool> sampleHits = new List<bool>();

    public Quaternion VisualLocalRotation
    {
        get => visual.localRotation;
        set => visual.localRotation = value;
    }

    private void Awake()
    {
        renderers = GetComponentsInChildren<Renderer>();
        block = new MaterialPropertyBlock();
    }

    public void Rotate90(int direction)
    {
        Vector3 before = visual.localEulerAngles;
        visual.Rotate(0f, 90f * direction, 0f, Space.Self);

        if (logRotation)
            Debug.Log($"[Ghost] Rotate90 on '{visual.name}' (ghost id {GetInstanceID()}): {before} -> {visual.localEulerAngles}", this);
    }

    /// Half extents and center of the box used for the overlap test.
    private void GetCheckBox(out Vector3 center, out Vector3 half)
    {
        Transform t = proxy.transform;

        half = Vector3.Scale(proxy.size * 0.5f, t.lossyScale);
        half.x = Mathf.Max(half.x - sideTolerance, MinHalf);
        half.z = Mathf.Max(half.z - sideTolerance, MinHalf);
        half.y = Mathf.Max(half.y, MinHalf);                 // no shrink on the up axis

        center = t.TransformPoint(proxy.center) + t.up * surfaceLift;
    }

    /// True when nothing in blockMask overlaps the footprint.
    public bool CheckSpace(LayerMask blockMask)
    {
        GetCheckBox(out Vector3 center, out Vector3 half);
        return !Physics.CheckBox(center, half, proxy.transform.rotation, blockMask,
                                 QueryTriggerInteraction.Ignore);
    }

    /// <summary>
    /// True only when EVERY sample point across the base touches a surface on surfaceMask,
    /// close to the base and facing the same way as the surface under the cursor.
    /// Works for floors, roofs and walls: the base is always the face along -up.
    /// </summary>
    public bool HasFullContact(LayerMask surfaceMask)
    {
        Transform t = proxy.transform;
        Vector3 ext = Vector3.Scale(proxy.size * 0.5f, t.lossyScale);
        Vector3 baseCenter = t.TransformPoint(proxy.center) - t.up * ext.y;

        int n = Mathf.Max(2, supportSamplesPerAxis);
        float reachX = Mathf.Max(ext.x - supportInset, 0f);
        float reachZ = Mathf.Max(ext.z - supportInset, 0f);
        float rayLength = RayStartHeight + supportTolerance;

        samplePoints.Clear();
        sampleHits.Clear();

        bool allTouching = true;

        for (int ix = 0; ix < n; ix++)
            for (int iz = 0; iz < n; iz++)
            {
                // -1..1 across the base, including both edges
                float u = (ix / (float)(n - 1)) * 2f - 1f;
                float v = (iz / (float)(n - 1)) * 2f - 1f;

                Vector3 point = baseCenter + t.right * (reachX * u) + t.forward * (reachZ * v);

                bool touching = Physics.Raycast(point + t.up * RayStartHeight, -t.up, out RaycastHit h,
                                                rayLength, surfaceMask, QueryTriggerInteraction.Ignore)
                                && Vector3.Angle(h.normal, t.up) <= supportNormalTolerance;

                samplePoints.Add(point);
                sampleHits.Add(touching);

                if (!touching) allTouching = false;   // keep sampling so the gizmo shows every point
            }

        return allTouching;
    }

    /// Logs everything the footprint touches on ANY layer, and whether blockMask can see it.
    public void DebugOverlaps(LayerMask blockMask)
    {
        GetCheckBox(out Vector3 center, out Vector3 half);

        var all = Physics.OverlapBox(center, half, proxy.transform.rotation, ~0,
                                     QueryTriggerInteraction.Collide);
        int logged = 0;

        foreach (var c in all)
        {
            if (c.transform.IsChildOf(transform)) continue;   // skip the ghost itself

            bool inMask = (blockMask.value & (1 << c.gameObject.layer)) != 0;
            Debug.Log($"[Ghost overlap] {c.name} | layer={LayerMask.LayerToName(c.gameObject.layer)} | " +
                      $"inBlockMask={inMask} | trigger={c.isTrigger} | enabled={c.enabled}", c);
            logged++;
        }

        if (logged == 0)
            Debug.Log("[Ghost overlap] Nothing touches the footprint box on any layer.");
    }

    public void SetValid(bool valid)
    {
        block.SetColor(BaseColorId, valid ? validColor : invalidColor);
        foreach (var r in renderers) r.SetPropertyBlock(block);
    }

    private void OnDrawGizmos()
    {
        if (!drawGizmo || proxy == null) return;

        // overlap test box
        GetCheckBox(out Vector3 center, out Vector3 half);
        Gizmos.color = Color.yellow;
        Gizmos.matrix = Matrix4x4.TRS(center, proxy.transform.rotation, Vector3.one);
        Gizmos.DrawWireCube(Vector3.zero, half * 2f);

        // contact samples: green = touching, red = nothing under it
        Gizmos.matrix = Matrix4x4.identity;
        for (int i = 0; i < samplePoints.Count; i++)
        {
            Gizmos.color = sampleHits[i] ? Color.green : Color.red;
            Gizmos.DrawSphere(samplePoints[i], 0.02f);
        }
    }
}