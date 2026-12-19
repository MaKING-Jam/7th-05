using System;
using System.Collections;
using UnityEngine;

[Serializable]
internal sealed class ShakeSettings
{
    [Tooltip("준비 회전 완료 후 좌우 최대 이동량 (로컬 유닛). 0이면 떨림 해제")]
    [Min(0)] public float amplitude = 0.025f;
    [Tooltip("초당 떨림 횟수 (Hz)")]
    [Min(0)] public float frequency = 12f;
    [Tooltip("두 손이 떨리는 동안 두 PalmPoint의 중점에서 재생하는 이펙트")]
    public ParticleSystem chargeEffect;
}

public sealed class ClapAnimation : MonoBehaviour
{
    [SerializeField] private ShakeSettings shakeSettings = new ShakeSettings();

    [Header("Clap")]
    [SerializeField, Min(0.01f)] private float clapDuration = 0.1f;
    [SerializeField] private AnimationCurve clapCurve = new AnimationCurve(
        new Keyframe(0, 0, 0, 0), new Keyframe(1, 1, 2, 2));
    [SerializeField, Min(0)] private float contactDuration = 0.08f;
    [Tooltip("반전 전 박수 이미지에서 손이 닿는 위치. 왼쪽 아래 (0,0), 오른쪽 위 (1,1)")]
    [SerializeField] private Vector2 contactPoint = new Vector2(0.98f, 0.55f);
    [SerializeField, Min(0.01f)] private float clapSpriteScale = 1.2f;

    [Header("Contact VFX")]
    [SerializeField] private ParticleSystem contactEffect;
    [SerializeField, Min(0.01f)] private float effectSpeed = 3f;
    [SerializeField] private int effectSortingOrder = 1;

    [Header("Return")]
    [SerializeField, Min(0.01f)] private float returnDuration = 0.2f;
    [SerializeField] private AnimationCurve returnCurve = new AnimationCurve(
        new Keyframe(0, 0, 2, 2), new Keyframe(1, 1, 0, 0));

    private sealed class HandMotion
    {
        private readonly PlayerController player;
        private Vector3 start;
        private Vector3 target;
        private bool wasLocked;

        public ClapAnimator Pose { get; }
        public Vector2 Palm => player.PalmPointPosition;

        public HandMotion(PlayerController player, ShakeSettings shake, bool usesLeftSprite)
        {
            this.player = player;
            Pose = new ClapAnimator(player.Animator, shake, usesLeftSprite);
        }

        public void Begin(Vector2 center, bool isLeft, Vector2 contactPoint, float spriteScale)
        {
            wasLocked = player.IsMovementLocked;
            player.SetMovementLocked(true);
            start = player.transform.position;
            target = start + (Vector3)(center - Palm);
            Pose.ShowClap(isLeft, Palm, contactPoint, spriteScale);
        }

        public void Move(float progress)
        {
            player.transform.position = Vector3.Lerp(start, target, progress);
        }

        public void Restore(bool wasClapping)
        {
            if (!player) return;
            if (wasClapping)
            {
                player.transform.position = start;
                player.SetMovementLocked(wasLocked);
            }
            Pose.RestorePose();
        }
    }

    private HandMotion first;
    private HandMotion second;
    private ParticleSystem chargeEffect;
    private bool firstIsLeft = true;
    public bool IsClapping { get; private set; }

    public void Initialize(PlayerController p1, PlayerController p2)
    {
        first = new HandMotion(p1, shakeSettings, usesLeftSprite: true);
        second = new HandMotion(p2, shakeSettings, usesLeftSprite: false);
    }

    private void UpdateSides()
    {
        float difference = first.Palm.x - second.Palm.x;
        if (!Mathf.Approximately(difference, 0f)) firstIsLeft = difference < 0f;
    }

    public void UpdatePrepare(bool nearby, Vector2 center)
    {
        if (IsClapping || !isActiveAndEnabled) return;
        UpdateSides();
        first.Pose.UpdatePose(nearby, firstIsLeft);
        second.Pose.UpdatePose(nearby, !firstIsLeft);

        if (!first.Pose.IsShaking || !second.Pose.IsShaking || !shakeSettings.chargeEffect)
        {
            StopCharge();
            return;
        }

        if (!chargeEffect)
            chargeEffect = Instantiate(shakeSettings.chargeEffect, transform, false);

        chargeEffect.transform.position = center;
        if (!chargeEffect.isPlaying) chargeEffect.Play(true);
        SfxManager.StartLoop("charge"); // [김유나] 기 모을 때 우오오옹 (이미 나고 있으면 그대로)
    }

    private void StopCharge()
    {
        SfxManager.StopLoop("charge");
        if (chargeEffect && !chargeEffect.isStopped)
            chargeEffect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    public void PlayClap(Vector2 center, Action<Vector2> onContact)
    {
        if (IsClapping || !isActiveAndEnabled) return;
        UpdateSides();
        IsClapping = true;
        StopCharge();
        first.Begin(center, firstIsLeft, contactPoint, clapSpriteScale);
        second.Begin(center, !firstIsLeft, contactPoint, clapSpriteScale);
        StartCoroutine(ClapRoutine(center, onContact));
    }

    private IEnumerator ClapRoutine(Vector2 center, Action<Vector2> onContact)
    {
        yield return MoveHands(clapDuration, clapCurve, false);
        PlayContactEffect(center);
        onContact?.Invoke(center);
        if (contactDuration > 0f) yield return new WaitForSeconds(contactDuration);
        yield return MoveHands(returnDuration, returnCurve, true);
        Restore();
    }

    private void PlayContactEffect(Vector2 center)
    {
        if (!contactEffect) return;

        // 원본의 반복 설정을 유지하고, 복제한 빛과 광선, 별만 한 주기 재생한다.
        var effect = Instantiate(contactEffect, center, contactEffect.transform.rotation);
        effect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        foreach (var particles in effect.GetComponentsInChildren<ParticleSystem>(true))
        {
            var main = particles.main;
            main.loop = false;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            main.simulationSpeed *= effectSpeed;
            if (particles.TryGetComponent<ParticleSystemRenderer>(out var renderer))
                renderer.sortingOrder += effectSortingOrder;
        }

        // 지속 방출의 첫 입자를 기다리지 않고 접촉 프레임에 빛을 표시한다.
        effect.Play(true);
        effect.Emit(1);
        // 프리팹의 CFXR_Effect가 자식 입자까지 소멸한 뒤 인스턴스를 제거한다.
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
        first?.Restore(IsClapping);
        second?.Restore(IsClapping);
        IsClapping = false;
    }

    public void Cancel()
    {
        StopCharge();
        StopAllCoroutines();
        Restore();
    }

    private void OnDisable() => Cancel();
}
