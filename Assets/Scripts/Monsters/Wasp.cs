using UnityEngine;

public class Wasp : MonsterBase
{
    [Header("Attack Settings")]
    [Tooltip("공격 간격은 매번 이 범위에서 무작위 (말벌 떼가 같이 공격하지 않게)")]
    [SerializeField] private float attackIntervalMin = 2f;
    [SerializeField] private float attackIntervalMax = 4f;
    [Tooltip("처음 공격까지 최소 시간 (스폰하자마자 공격하지 않게)")]
    [SerializeField] private float firstAttackMin = 1f;
    [SerializeField] private float warningDuration = 0.5f;
    [SerializeField] private float dashSpeed = 7f;
    [SerializeField] private float maxDashDistance = 4.8f;
    [SerializeField] private float handHitRadius = 0.5f;
    [SerializeField] private float stunDuration = 3f;

    [Header("Visual Settings")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [Tooltip("공격 예고 때 돌진 경로 화살표")]
    [SerializeField] private bool showDashArrow = true;
    [SerializeField] private Color arrowColor = new Color(1f, 0.15f, 0.1f, 0.75f);
    [SerializeField] private float arrowWidth = 0.1f;

    private enum AttackState
    {
        Normal,
        Warning,
        Dashing
    }

    private AttackState attackState = AttackState.Normal;

    private float attackTimer = 0f;
    private float nextAttackTime;
    private float warningTimer = 0f;
    private float dashDistance = 0f;

    private Vector2 dashDirection;
    private bool hasHitHand = false;
    private DashArrow arrow;

    private Color originalColor;

    protected override void Awake()
    {
        base.Awake();

        // SpriteRenderer 연결 및 원래 색상 저장
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        if (spriteRenderer != null)
        {
            originalColor = spriteRenderer.color;
        }

        // 처음 공격 시점을 말벌마다 다르게
        nextAttackTime = Random.Range(firstAttackMin, attackIntervalMax);
    }

    protected override void Update()
    {
        base.Update();

        if (IsDead || MonsterStatus.IsLocked(gameObject))
            return;

        switch (attackState)
        {
            case AttackState.Normal:
                UpdateAttackTimer();
                break;

            case AttackState.Warning:
                UpdateWarning();
                break;
        }
    }

    // 경고 중에는 정지하고, 돌진 중에는 돌진 이동
    protected override void Move()
    {
        if (attackState == AttackState.Warning)
        {
            // 공격 예고 중 이동 정지
            return;
        }

        if (attackState == AttackState.Dashing)
        {
            MoveDuringDash();
        }
        else
        {
            base.Move();
        }
    }

    // 공격 주기 확인
    private void UpdateAttackTimer()
    {
        attackTimer += Time.deltaTime;

        if (attackTimer >= nextAttackTime)
        {
            StartWarning();
        }
    }

    // 가장 가까운 손을 대상으로 공격 예고
    private void StartWarning()
    {
        IHand targetHand = HandRegistry.Nearest(transform.position);

        if (targetHand == null)
            return;

        Vector2 direction =
            targetHand.Position - (Vector2)transform.position;

        if (direction.sqrMagnitude < 0.0001f)
            return;

        dashDirection = direction.normalized;

        attackState = AttackState.Warning;
        warningTimer = 0f;
        attackTimer = 0f;
        nextAttackTime = Random.Range(attackIntervalMin, attackIntervalMax);
        dashDistance = 0f;
        hasHitHand = false;

        if (showDashArrow)
        {
            if (arrow == null) arrow = DashArrow.Create(transform, arrowColor, arrowWidth);
            arrow.Show(transform.position, dashDirection, maxDashDistance);
        }
    }

    // 0.5초간 공격 예고
    private void UpdateWarning()
    {
        warningTimer += Time.deltaTime;

        if (warningTimer >= warningDuration)
        {
            attackState = AttackState.Dashing;
            warningTimer = 0f;

            // 돌진 시작 시 빨간색으로 변경
            if (spriteRenderer != null)
            {
                spriteRenderer.color = Color.red;
            }
        }
    }

    // 직선 돌진
    private void MoveDuringDash()
    {
        float remainingDistance = maxDashDistance - dashDistance;

        if (remainingDistance <= 0f)
        {
            EndDash();
            return;
        }

        float moveDistance = Mathf.Min(
            dashSpeed * Time.deltaTime,
            remainingDistance
        );

        Vector2 nextPosition =
            (Vector2)transform.position
            + dashDirection * moveDistance;

        // [김유나] 화면 밖·타이머 자리로 나가지 않게 (예전엔 movementArea 가 없으면 검사 안 함)
        if (ClampToArea(ref nextPosition))
        {
            transform.position = nextPosition;
            CheckHandHit();
            EndDash();
            return;
        }

        transform.position = nextPosition;
        dashDistance += moveDistance;

        CheckHandHit();

        if (dashDistance >= maxDashDistance)
        {
            EndDash();
        }
    }

    // 양손 피격 판정
    private void CheckHandHit()
    {
        if (hasHitHand)
            return;

        CheckOneHandHit(HandRegistry.Left);
        CheckOneHandHit(HandRegistry.Right);
    }

    private void CheckOneHandHit(IHand hand)
    {
        if (hand == null || hasHitHand)
            return;

        float distance = Vector2.Distance(
            transform.position,
            hand.Position
        );

        if (distance <= handHitRadius)
        {
            hasHitHand = true;
            hand.Stun(stunDuration);
        }
    }

    // 돌진 종료
    private void EndDash()
    {
        attackState = AttackState.Normal;
        dashDistance = 0f;
        if (arrow != null) arrow.Hide();

        // 원래 색상으로 복구
        if (spriteRenderer != null)
        {
            spriteRenderer.color = originalColor;
        }
    }
}
