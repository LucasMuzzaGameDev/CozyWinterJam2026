using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Goes on the root of a hanging object's prefab (both the ghost and the final one).
/// Draws the cord from a list of world space points and places bulbs along it.
/// </summary>
[RequireComponent(typeof(LineRenderer))]
public class HangingLine : MonoBehaviour
{
    [SerializeField] private LineRenderer line;

    [Header("Bulbs (optional)")]
    [Tooltip("The bulb's pivot should be its top (where it hangs from the cord). Colliders on it make it a surface.")]
    [SerializeField] private GameObject bulbPrefab;
    [Tooltip("Distance between bulbs along the cord (metres)")]
    [SerializeField, Min(0.05f)] private float bulbSpacing = 0.4f;

    [Header("Preview tint (ghost prefab only)")]
    [SerializeField] private Color validColor = new Color(0.4f, 1f, 0.5f, 0.8f);
    [SerializeField] private Color invalidColor = new Color(1f, 0.3f, 0.3f, 0.8f);

    private readonly List<Transform> bulbs = new List<Transform>();

    /// Length of the cord in metres, set by Build. Handy for scoring.
    public float Length { get; private set; }
    public int BulbCount { get; private set; }

    private void Awake() => EnsureLine();

    private void EnsureLine()
    {
        if (line == null) line = GetComponent<LineRenderer>();
        line.useWorldSpace = true;
    }

    public void Build(IReadOnlyList<Vector3> points)
    {
        EnsureLine();

        line.positionCount = points.Count;
        for (int i = 0; i < points.Count; i++)
            line.SetPosition(i, points[i]);

        Length = 0f;
        for (int i = 1; i < points.Count; i++)
            Length += Vector3.Distance(points[i - 1], points[i]);

        PlaceBulbs(points);
    }

    /// Tints the cord for the preview. Needs a LineRenderer material that uses vertex colors.
    public void SetValid(bool valid)
    {
        EnsureLine();
        Color c = valid ? validColor : invalidColor;
        line.startColor = c;
        line.endColor = c;
    }

    private void PlaceBulbs(IReadOnlyList<Vector3> points)
    {
        int used = 0;

        if (bulbPrefab != null && points.Count > 1)
        {
            float nextAt = bulbSpacing * 0.5f;
            float travelled = 0f;

            for (int i = 1; i < points.Count; i++)
            {
                Vector3 a = points[i - 1];
                Vector3 b = points[i];
                float segment = Vector3.Distance(a, b);
                if (segment <= 0f) continue;

                while (nextAt <= travelled + segment)
                {
                    float t = (nextAt - travelled) / segment;
                    GetBulb(used++).position = Vector3.Lerp(a, b, t);
                    nextAt += bulbSpacing;
                }

                travelled += segment;
            }
        }

        // Bulbs are pooled: the preview rebuilds every frame without creating garbage
        for (int i = used; i < bulbs.Count; i++)
            bulbs[i].gameObject.SetActive(false);

        BulbCount = used;
    }

    private Transform GetBulb(int index)
    {
        while (bulbs.Count <= index)
            bulbs.Add(Instantiate(bulbPrefab, transform).transform);

        Transform bulb = bulbs[index];
        if (!bulb.gameObject.activeSelf) bulb.gameObject.SetActive(true);
        return bulb;
    }
}