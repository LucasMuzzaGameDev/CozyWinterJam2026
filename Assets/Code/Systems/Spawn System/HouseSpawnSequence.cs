using System;
using UnityEngine;

public class HouseSpawnSequence : MonoBehaviour
{
    [SerializeField] private AudioSource audioSource;

    [Tooltip("Played in this order. Leave empty to auto-collect in hierarchy order.")]
    [SerializeField] private SpawnTween[] tweens;

    private Collider[] colliders;
    private bool isPlaying;
    private int nextIndex;
    private Action onSequenceComplete;

    private void Awake()
    {
        if (tweens == null || tweens.Length == 0)
            tweens = GetComponentsInChildren<SpawnTween>(true);

        colliders = GetComponentsInChildren<Collider>(true);

        // Only hides the parts. Never reads or writes the values set in the inspector.
        foreach (var t in tweens)
            if (t != null)
                t.gameObject.SetActive(false);

        SetColliders(false);
    }

    private void Start()
    {
        Play();
    }


    public void Play(Action onComplete = null)
    {
        if (isPlaying) return;

        isPlaying = true;
        nextIndex = 0;
        onSequenceComplete = onComplete;

        PlayNext();
    }

    private void PlayNext()
    {
        // Skip empty slots
        while (nextIndex < tweens.Length && tweens[nextIndex] == null)
            nextIndex++;

        if (nextIndex >= tweens.Length)
        {
            Finish();
            return;
        }

        var tween = tweens[nextIndex];
        nextIndex++;

        // The timer runs on this (always active) object, not on the hidden part
        if (tween.delay > 0f)
            LeanTween.delayedCall(gameObject, tween.delay, () => tween.Play(audioSource, PlayNext));
        else
            tween.Play(audioSource, PlayNext);
    }

    private void Finish()
    {
        SetColliders(true);
        isPlaying = false;

        var callback = onSequenceComplete;
        onSequenceComplete = null;
        callback?.Invoke();
    }

    private void SetColliders(bool enabled)
    {
        foreach (var c in colliders)
            if (c != null) c.enabled = enabled;
    }

    private void OnDestroy() => LeanTween.cancel(gameObject);
}