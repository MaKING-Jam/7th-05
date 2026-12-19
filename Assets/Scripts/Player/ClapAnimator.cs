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
    private readonly bool usesLeftSprite;
    private readonly Sprite originalSprite;
    private readonly bool originalFlipX;
    private readonly Vector3 originalScale;
    private readonly Vector3 originalOffset;
    private float shakePhase;

    public bool IsShaking { get; private set; }

    public ClapAnimator(Animator animator, ShakeSettings shake, bool usesLeftSprite)
    {
        this.usesLeftSprite = usesLeftSprite;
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

    public void ShowClap(bool isLeft, Vector2 palmPosition, Vector2 contactPoint, float spriteScale)
    {
        StopShake();
        // 박수 클립은 플레이어의 소매 색을 유지하고, 위치에 따라 방향만 바꾼다.
        animator.SetBool(Left, usesLeftSprite);
        animator.SetBool(Preparing, false);
        animator.SetBool(Clapping, true);
        // 좌우 전용 이미지의 손바닥 접점은 서로 대칭이다.
        animator.Update(0f);
        if (!usesLeftSprite) contactPoint.x = 1f - contactPoint.x;
        AlignClapSprite(palmPosition, contactPoint, spriteScale, isLeft != usesLeftSprite);
    }

    private void AlignClapSprite(Vector2 palmPosition, Vector2 contactPoint, float spriteScale, bool mirror)
    {
        Sprite sprite = visual.sprite;
        float originalHeight = originalSprite.rect.height / originalSprite.pixelsPerUnit;
        float clapHeight = sprite.rect.height / sprite.pixelsPerUnit;
        // 클립이 flipX를 제어하므로 Visual의 X축만 반전한다.
        Vector3 scale = originalScale * (originalHeight / clapHeight * spriteScale);
        if (mirror) scale.x = -scale.x;
        visual.transform.localScale = scale;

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
