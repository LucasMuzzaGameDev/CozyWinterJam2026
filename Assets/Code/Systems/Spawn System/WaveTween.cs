using System;
using UnityEngine;

public class WaveTween : SpawnTween
{
    public enum OriginMode { Transform, MinXMinZ, MaxXMinZ, MinXMaxZ, MaxXMaxZ }

    [Serializable]
    public class Item
    {
        public Transform target;
        public Vector3 finalScale = Vector3.one;
    }

    [Header("Wave")]
    public Item[] items;

    [Tooltip("Where the wave starts. Corners are measured on the XZ plane, in this object's local space.")]
    public OriginMode originMode = OriginMode.MinXMinZ;
    [Tooltip("Only used when Origin Mode is Transform")]
    public Transform originTransform;

    [Tooltip("Time between the first item and the last item starting")]
    public float spreadDuration = 0.6f;
    [Tooltip("Random extra delay per item, so it feels less mechanical")]
    public float jitter = 0.05f;

    [Header("Per item feedback (optional)")]
    public AudioClip itemSound;

    private int remaining;

    protected override void ApplyStartState()
    {
        foreach (var item in items)
            if (item.target != null)
                item.target.gameObject.SetActive(false);
    }

    protected override void OnPlay()
    {
        remaining = 0;
        foreach (var item in items)
            if (item.target != null) remaining++;

        if (remaining == 0)
        {
            Complete();
            return;
        }

        Vector3 origin = GetOrigin();

        // Distance of every item from the origin, on the XZ plane
        var distances = new float[items.Length];
        float maxDistance = 0f;

        for (int i = 0; i < items.Length; i++)
        {
            if (items[i].target == null) continue;

            Vector3 p = transform.InverseTransformPoint(items[i].target.position);
            distances[i] = new Vector2(p.x - origin.x, p.z - origin.z).magnitude;
            maxDistance = Mathf.Max(maxDistance, distances[i]);
        }

        for (int i = 0; i < items.Length; i++)
        {
            var item = items[i];
            if (item.target == null) continue;

            float normalized = maxDistance > 0f ? distances[i] / maxDistance : 0f;
            float itemDelay = normalized * spreadDuration + UnityEngine.Random.Range(0f, jitter);

            // The wave object is active by now (Play activates it), so this timer is safe
            LeanTween.delayedCall(gameObject, itemDelay, () => PopItem(item));
        }
    }

    private void PopItem(Item item)
    {
        var go = item.target.gameObject;

        item.target.localScale = Vector3.zero;   // before activating, so there's no flash
        go.SetActive(true);

        if (itemSound != null && Audio != null) Audio.PlayOneShot(itemSound);

        LeanTween.scale(go, item.finalScale, duration)
                 .setEase(ease)
                 .setOnComplete(() =>
                 {
                     remaining--;
                     if (remaining <= 0) Complete();
                 });
    }

    private Vector3 GetOrigin()
    {
        if (originMode == OriginMode.Transform && originTransform != null)
            return transform.InverseTransformPoint(originTransform.position);

        float minX = float.MaxValue, maxX = float.MinValue;
        float minZ = float.MaxValue, maxZ = float.MinValue;

        foreach (var item in items)
        {
            if (item.target == null) continue;
            Vector3 p = transform.InverseTransformPoint(item.target.position);
            minX = Mathf.Min(minX, p.x); maxX = Mathf.Max(maxX, p.x);
            minZ = Mathf.Min(minZ, p.z); maxZ = Mathf.Max(maxZ, p.z);
        }

        switch (originMode)
        {
            case OriginMode.MaxXMinZ: return new Vector3(maxX, 0f, minZ);
            case OriginMode.MinXMaxZ: return new Vector3(minX, 0f, maxZ);
            case OriginMode.MaxXMaxZ: return new Vector3(maxX, 0f, maxZ);
            default: return new Vector3(minX, 0f, minZ);
        }
    }

    protected override void OnDestroy()
    {
        foreach (var item in items)
            if (item.target != null) LeanTween.cancel(item.target.gameObject);

        base.OnDestroy();
    }

#if UNITY_EDITOR
    [ContextMenu("Collect direct children as items")]
    private void CollectChildren()
    {
        UnityEditor.Undo.RecordObject(this, "Collect children");
        items = new Item[transform.childCount];
        for (int i = 0; i < items.Length; i++)
        {
            Transform child = transform.GetChild(i);
            items[i] = new Item { target = child, finalScale = child.localScale };
        }
        UnityEditor.EditorUtility.SetDirty(this);
    }

    [ContextMenu("Capture item scales from current transforms")]
    private void CaptureItemScales()
    {
        UnityEditor.Undo.RecordObject(this, "Capture item scales");
        foreach (var item in items)
            if (item.target != null) item.finalScale = item.target.localScale;
        UnityEditor.EditorUtility.SetDirty(this);
    }
#endif
}