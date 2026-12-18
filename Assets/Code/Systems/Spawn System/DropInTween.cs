using UnityEngine;

public class DropInTween : SpawnTween
{
    [Header("Drop")]
    public Vector3 finalLocalPosition;
    [Tooltip("How far above its final position it starts")]
    public float dropHeight = 2f;

    protected override void ApplyStartState()
    {
        transform.localScale = finalScale;
        transform.localPosition = finalLocalPosition + Vector3.up * dropHeight;
    }

    protected override void OnPlay()
    {
        LeanTween.moveLocal(gameObject, finalLocalPosition, duration)
                 .setEase(ease)
                 .setOnComplete(Complete);
    }

#if UNITY_EDITOR
    protected override void CaptureFinalValues()
    {
        base.CaptureFinalValues();
        UnityEditor.Undo.RecordObject(this, "Capture final position");
        finalLocalPosition = transform.localPosition;
        UnityEditor.EditorUtility.SetDirty(this);
    }
#endif
}