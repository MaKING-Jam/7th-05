using UnityEngine;

// 개별 손의 시각적 표현만 담당한다. 전환 조건과 시점은 Player.controller에서 관리한다.
internal sealed class ClapAnimator
{
    private const int BaseLayer = 0;
    private static readonly int Preparing = Animator.StringToHash("IsPreparing");
    private static readonly int Left = Animator.StringToHash("IsLeft");
    private static readonly int Clapping = Animator.StringToHash("IsClapping");
    private static readonly int ShakeTag = Animator.StringToHash("Shake");

    private readonly Animator animator;
    private readonly SpriteRenderer visual;
    private readonly ShakeSettings shake;
    private readonly Sprite originalSprite;
    private readonly bool originalFlipX;
    private readonly Vector3 originalScale;
    private readonly Vector3 originalOffset;
    private float shakePhase;

    public bool IsShaking { get; private set; }

    public ClapAnimator(Animator animator, ShakeSettings shake)
    {
        this.animator = animator;
        this.shake = shake;
        visual = animator.GetComponent<SpriteRenderer>();
        originalSprite = visual.sprite;
        originalFlipX = visual.flipX;
        originalScale = visual.transform.localScale;
        originalOffset = visual.transform.localPosition;
    }

    public void UpdatePose(bool preparing, bool isLeft)
    {
        animator.SetBool(Left, isLeft);
        animator.SetBool(Preparing, preparing);

        if (!preparing || shake.amplitude <= 0f || shake.frequency <= 0f ||
            animator.IsInTransition(BaseLayer) ||
            animator.GetCurrentAnimatorStateInfo(BaseLayer).tagHash != ShakeTag)
        {
            StopShake();
            return;
        }

        IsShaking = true;
        shakePhase = Mathf.Repeat(shakePhase + Time.deltaTime * shake.frequency, 1f);
        float x = Mathf.Sin(shakePhase * 2f * Mathf.PI) * shake.amplitude;
        visual.transform.localPosition = originalOffset + Vector3.right * (isLeft ? x : -x);
    }

    private void StopShake()
    {
        IsShaking = false;
        shakePhase = 0f;
        visual.transform.localPosition = originalOffset;
    }

    public void ShowClap(bool isLeft, Vector2 palmPosition, Vector2 contactPoint)
    {
        StopShake();
        animator.SetBool(Left, isLeft);
        animator.SetBool(Preparing, false);
        animator.SetBool(Clapping, true);
        // 새 스프라이트와 반전 방향을 이번 프레임의 정렬 계산에 사용한다.
        animator.Update(0f);
        AlignClapSprite(palmPosition, contactPoint);
    }

    private void AlignClapSprite(Vector2 palmPosition, Vector2 contactPoint)
    {
        Sprite sprite = visual.sprite;
        float originalHeight = originalSprite.rect.height / originalSprite.pixelsPerUnit;
        float clapHeight = sprite.rect.height / sprite.pixelsPerUnit;
        visual.transform.localScale = originalScale * (originalHeight / clapHeight);

        Vector2 offset = (Vector2.Scale(sprite.rect.size, contactPoint) - sprite.pivot) / sprite.pixelsPerUnit;
        if (visual.flipX) offset.x = -offset.x;
        Vector2 worldContact = visual.transform.TransformPoint(offset);
        visual.transform.position += (Vector3)(palmPosition - worldContact);
    }

    public void RestorePose()
    {
        if (!visual) return;
        if (animator.isActiveAndEnabled)
        {
            animator.SetBool(Preparing, false);
            animator.SetBool(Clapping, false);
            animator.Update(0f);
        }
        visual.sprite = originalSprite;
        visual.flipX = originalFlipX;
        visual.transform.localScale = originalScale;
        StopShake();
    }
}
