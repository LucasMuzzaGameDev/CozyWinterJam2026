using UnityEngine;

public class PlaceableGhost : MonoBehaviour
{
    [SerializeField] private Transform visual;        // child that holds the 90° rotation
    [SerializeField] private BoxCollider proxy;       // on the visual child (can be disabled)
    [SerializeField] private Color validColor = new Color(0.4f, 1f, 0.5f, 0.5f);
    [SerializeField] private Color invalidColor = new Color(1f, 0.3f, 0.3f, 0.5f);

    private const float Skin = 0.03f;
    private Renderer[] renderers;
    private MaterialPropertyBlock block;
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor"); // URP Lit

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

    public void Rotate90(int direction) => visual.Rotate(0f, 90f * direction, 0f, Space.Self);

    public bool CheckSpace(LayerMask blockMask)
    {
        Transform t = proxy.transform;

        Vector3 half = Vector3.Scale(proxy.size * 0.5f, t.lossyScale) - Vector3.one * Skin;
        half = Vector3.Max(half, Vector3.one * 0.005f);

        Vector3 center = t.TransformPoint(proxy.center) + t.up * Skin;

        return !Physics.CheckBox(center, half, t.rotation, blockMask, QueryTriggerInteraction.Ignore);
    }

    public void SetValid(bool valid)
    {
        block.SetColor(BaseColorId, valid ? validColor : invalidColor);
        foreach (var r in renderers) r.SetPropertyBlock(block);
    }
}