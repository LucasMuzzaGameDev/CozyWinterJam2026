using System;
using UnityEngine;

[DisallowMultipleComponent]
public abstract class SpawnTween : MonoBehaviour
{
    [Header("Timing")]
    [Tooltip("Extra seconds to wait AFTER the previous step has finished. 0 = starts immediately.")]
    public float delay;
    public float duration = 0.35f;
    public LeanTweenType ease = LeanTweenType.easeOutBack;

    [Header("Final state (set by you)")]
    public Vector3 finalScale = Vector3.one;

    [Header("Feedback (optional)")]
    [Tooltip("Do NOT parent this under the tweened object, it would be disabled until the step starts")]
    public ParticleSystem puff;
    public AudioClip sound;

    protected AudioSource Audio { get; private set; }

    private Action onComplete;

    /// Called by the sequence when it is this step's turn (the delay has already elapsed).
    public void Play(AudioSource audioSource, Action onComplete)
    {
        Audio = audioSource;
        this.onComplete = onComplete;

        // Starting state is set BEFORE activating, so there's no one-frame flash
        ApplyStartState();
        gameObject.SetActive(true);

        if (puff != null) puff.Play();
        if (sound != null && audioSource != null) audioSource.PlayOneShot(sound);

        OnPlay();
    }

    protected abstract void ApplyStartState();
    protected abstract void OnPlay();

    /// Subclasses call this when their animation is completely finished.
    protected void Complete()
    {
        var callback = onComplete;
        onComplete = null;
        callback?.Invoke();
    }

    protected virtual void OnDestroy() => LeanTween.cancel(gameObject);

#if UNITY_EDITOR
    [ContextMenu("Capture final values from current transform")]
    protected virtual void CaptureFinalValues()
    {
        UnityEditor.Undo.RecordObject(this, "Capture final values");
        finalScale = transform.localScale;
        UnityEditor.EditorUtility.SetDirty(this);
    }
#endif
}