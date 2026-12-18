using UnityEngine;

public class PopTween : SpawnTween
{
    protected override void ApplyStartState()
    {
        transform.localScale = Vector3.zero;
    }

    protected override void OnPlay()
    {
        LeanTween.scale(gameObject, finalScale, duration)
                 .setEase(ease)
                 .setOnComplete(Complete);
    }
}