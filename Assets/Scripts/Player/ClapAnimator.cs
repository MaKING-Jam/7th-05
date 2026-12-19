using UnityEngine;

// 한 손의 자세와 박수 전후 위치를 관리한다.
internal sealed class ClapAnimator
{
    private static readonly int Idle = Animator.StringToHash("Base Layer.Idle");
    private static readonly int PrepareLeft = Animator.StringToHash("Base Layer.PrepareLeft");
    private static readonly int PrepareRight = Animator.StringToHash("Base Layer.PrepareRight");
    private static readonly int ClapLeft = Animator.StringToHash("Base Layer.ClapLeft");
    private static readonly int ClapRight = Animator.StringToHash("Base Layer.ClapRight");

    private readonly PlayerController player;
    private readonly Animator animator;
    private readonly SpriteRenderer visual;
    private readonly Sprite originalSprite;
    private readonly Vector3 originalScale;
    private readonly Vector3 originalOffset;
    private int state = Idle;
    private float shakePhase;
    private Vector3 start;
    private Vector3 target;

    public Vector2 Palm => player.PalmPointPosition;

    public ClapAnimator(PlayerController player)
    {
        this.player = player;
        animator = player.Animator;
        visual = animator.GetComponent<SpriteRenderer>();
        originalSprite = visual.sprite;
        originalScale = visual.transform.localScale;
        originalOffset = visual.transform.localPosition;
    }

    public void Prepare(bool nearby, bool left, float transition, float amplitude, float frequency)
    {
        int next = !nearby ? Idle : left ? PrepareLeft : PrepareRight;
        if (state != next)
        {
            StopShake();
            state = next;
            animator.CrossFadeInFixedTime(next, transition, 0, 0f);
            return;
        }

        if (!nearby) return;
        var clip = animator.GetCurrentAnimatorStateInfo(0);
        if (animator.IsInTransition(0) || clip.fullPathHash != next ||
            clip.normalizedTime < 1f || amplitude <= 0f || frequency <= 0f)
        {
            StopShake();
            return;
        }

        // 판정 좌표는 유지하고 양손의 Visual만 반대 방향으로 흔든다.
        shakePhase = Mathf.Repeat(shakePhase + Time.deltaTime * frequency, 1f);
        float x = Mathf.Sin(shakePhase * 2f * Mathf.PI) * amplitude;
        visual.transform.localPosition = originalOffset + Vector3.right * (left ? x : -x);
    }

    private void StopShake()
    {
        shakePhase = 0f;
        visual.transform.localPosition = originalOffset;
    }

    public void Begin(Vector2 center, bool left, Vector2 contactPoint)
    {
        StopShake();
        player.SetMovementLocked(true);
        start = player.transform.position;
        target = start + (Vector3)(center - Palm);
        state = left ? ClapLeft : ClapRight;
        animator.Play(state, 0, 0f);
        animator.Update(0f);

        // 원본 이미지의 높이를 유지하고, 반전 전 이미지의 접촉점을 PalmPoint에 맞춘다.
        Sprite sprite = visual.sprite;
        float height = originalSprite.rect.height / originalSprite.pixelsPerUnit;
        visual.transform.localScale = originalScale * (height * sprite.pixelsPerUnit / sprite.rect.height);
        Vector2 offset = (Vector2.Scale(sprite.rect.size, contactPoint) - sprite.pivot) / sprite.pixelsPerUnit;
        if (visual.flipX) offset.x = -offset.x;
        Vector3 point = visual.transform.TransformPoint(offset);
        visual.transform.position += (Vector3)(Palm - (Vector2)point);
    }

    public void Move(float progress)
    {
        player.transform.position = Vector3.Lerp(start, target, progress);
    }

    public void Reset(bool wasClapping)
    {
        if (!player) return;
        if (wasClapping)
        {
            player.transform.position = start;
            player.SetMovementLocked(false);
        }

        state = Idle;
        if (animator.isActiveAndEnabled)
        {
            animator.Play(Idle, 0, 0f);
            animator.Update(0f);
        }
        visual.sprite = originalSprite;
        visual.flipX = false;
        visual.transform.localScale = originalScale;
        StopShake();
    }
}
