using System;
using System.Collections;
using UnityEngine;

public sealed class ClapAnimation : MonoBehaviour
{
    [Header("Prepare")]
    [SerializeField, Min(0)] private float transitionDuration = 0.1f;

    [Header("Prepare Shake")]
    [Tooltip("준비 회전 완료 후 좌우 최대 이동량 (로컬 유닛). 0이면 떨림 해제")]
    [SerializeField, Min(0)] private float shakeAmplitude = 0.025f;
    [Tooltip("초당 떨림 횟수 (Hz)")]
    [SerializeField, Min(0)] private float shakeFrequency = 12f;

    [Header("Clap")]
    [SerializeField, Min(0.01f)] private float clapDuration = 0.1f;
    [SerializeField] private AnimationCurve clapCurve = new AnimationCurve(
        new Keyframe(0, 0, 0, 0), new Keyframe(1, 1, 2, 2));
    [SerializeField, Min(0)] private float contactDuration = 0.08f;
    [Tooltip("반전 전 박수 이미지에서 손이 닿는 위치. 왼쪽 아래 (0,0), 오른쪽 위 (1,1)")]
    [SerializeField] private Vector2 contactPoint = new Vector2(0.85f, 0.55f);

    [Header("Return")]
    [SerializeField, Min(0.01f)] private float returnDuration = 0.2f;
    [SerializeField] private AnimationCurve returnCurve = new AnimationCurve(
        new Keyframe(0, 0, 2, 2), new Keyframe(1, 1, 0, 0));

    private ClapAnimator first;
    private ClapAnimator second;
    private bool firstIsLeft = true;
    public bool IsClapping { get; private set; }

    public void Initialize(PlayerController p1, PlayerController p2)
    {
        first = new ClapAnimator(p1);
        second = new ClapAnimator(p2);
    }

    private void UpdateSides()
    {
        float difference = first.Palm.x - second.Palm.x;
        if (!Mathf.Approximately(difference, 0f)) firstIsLeft = difference < 0f;
    }

    public void UpdatePrepare(bool nearby)
    {
        if (IsClapping || !isActiveAndEnabled) return;
        UpdateSides();
        first.Prepare(nearby, firstIsLeft, transitionDuration, shakeAmplitude, shakeFrequency);
        second.Prepare(nearby, !firstIsLeft, transitionDuration, shakeAmplitude, shakeFrequency);
    }

    public void PlayClap(Vector2 center, Action<Vector2> onContact)
    {
        if (IsClapping || !isActiveAndEnabled) return;
        UpdateSides();
        IsClapping = true;
        first.Begin(center, firstIsLeft, contactPoint);
        second.Begin(center, !firstIsLeft, contactPoint);
        StartCoroutine(ClapRoutine(center, onContact));
    }

    private IEnumerator ClapRoutine(Vector2 center, Action<Vector2> onContact)
    {
        yield return MoveHands(clapDuration, clapCurve, false);
        onContact?.Invoke(center);
        if (contactDuration > 0f) yield return new WaitForSeconds(contactDuration);
        yield return MoveHands(returnDuration, returnCurve, true);
        Restore();
    }

    private IEnumerator MoveHands(float duration, AnimationCurve curve, bool returning)
    {
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
        {
            float t = curve.Evaluate(elapsed / duration);
            float progress = returning ? 1f - t : t;
            first.Move(progress);
            second.Move(progress);
            yield return null;
        }
        first.Move(returning ? 0f : 1f);
        second.Move(returning ? 0f : 1f);
    }

    private void Restore()
    {
        first?.Reset(IsClapping);
        second?.Reset(IsClapping);
        IsClapping = false;
    }

    public void Cancel()
    {
        StopAllCoroutines();
        Restore();
    }

    private void OnDisable() => Cancel();
}
