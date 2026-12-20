using UnityEngine;

public class BigWasp : MonsterBase
{
    [Header("Attack Settings")]
    [SerializeField] private float attackInterval = 3f;
    [SerializeField] private float warningDuration = 0.5f;
    [SerializeField] private float dashSpeed = 6f;
    [SerializeField] private float dashDuration = 0.8333f; // [김유나] 이동 거리 = 속도 6 × 시간 = 5 (원래 3)
    [SerializeField] private float handHitRadius = 0.5f;
    [SerializeField] private float stunDuration = 3f;

    [Header("Visual Settings")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [Tooltip("공격 예고 때 돌진 경로 화살표")]
    [SerializeField] private bool showDashArrow = true;
    [SerializeField] private Color arrowColor = new Color(1f, 0.15f, 0.1f, 0.75f);
    [SerializeField] private float arrowWidth = 0.18f;

    [Header("Initial Spawn Settings")]
    [SerializeField] private int initialWaspCount = 3;
    [SerializeField] private Wasp waspPrefab;

    private enum AttackState
    {
        Normal,
        Warning,
        Dashing
    }

    private AttackState attackState = AttackState.Normal;

    private float attackTimer = 0f;
    private float warningTimer = 0f;
    private float dashTimer = 0f;

    private Vector2 dashDirection;
    private bool hasHitHand = false;
    private DashArrow arrow;

    private Color originalColor;

    protected override void Awake()
    {
        base.Awake();

        // [김유나] 머리 위 체력바
        if (GetComponent<BossHealthBar>() == null) gameObject.AddComponent<BossHealthBar>();

        // SpriteRenderer 연결 및 원래 색상 저장
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        if (spriteRenderer != null)
        {
            originalColor = spriteRenderer.color;
        }

        SpawnInitialWasps();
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

    // 보스 등장 시 일반 말벌 3마리 생성
    private void SpawnInitialWasps()
    {
        if (waspPrefab == null)
        {
            Debug.LogWarning("일반 말벌 Prefab이 연결되지 않았습니다.");
            return;
        }

        for (int i = 0; i < initialWaspCount; i++)
        {
            Vector3 spawnPosition = transform.position
                + (Vector3)(Random.insideUnitCircle * 1f);

            Wasp wasp = Instantiate(
                waspPrefab,
                spawnPosition,
                Quaternion.identity
            );

            GameEvents.RaiseMonsterSpawned(wasp.gameObject);
        }
    }

    // 경고 중에는 정지하고, 돌진 중에는 돌진 이동
    protected override void Move()
    {
        if (attackState == AttackState.Warning)
        {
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

        if (attackTimer >= attackInterval)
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
        dashTimer = 0f;
        hasHitHand = false;

        if (showDashArrow)
        {
            if (arrow == null) arrow = DashArrow.Create(transform, arrowColor, arrowWidth);
            arrow.Show(transform.position, dashDirection, dashSpeed * dashDuration);
        }
    }

    // 0.5초간 공격 예고
    private void UpdateWarning()
    {
        warningTimer += Time.deltaTime;

        if (warningTimer >= warningDuration)
        {
            attackState = AttackState.Dashing;
            dashTimer = 0f;

            // 돌진 시작 시 빨간색으로 변경
            if (spriteRenderer != null)
            {
                spriteRenderer.color = Color.red;
            }
        }
    }

    // 0.5초간 직선 돌진
    private void MoveDuringDash()
    {
        if (dashTimer >= dashDuration)
        {
            EndDash();
            return;
        }

        float moveDistance = dashSpeed * Time.deltaTime;

        Vector2 nextPosition =
            (Vector2)transform.position
            + dashDirection * moveDistance;

        // [김유나] 타이머 자리도 막음
        if (ClampToArea(ref nextPosition))
        {
            transform.position = nextPosition;
            CheckHandHit();
            EndDash();
            return;
        }

        transform.position = nextPosition;

        dashTimer += Time.deltaTime;

        CheckHandHit();

        if (dashTimer >= dashDuration)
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
        dashTimer = 0f;
        if (arrow != null) arrow.Hide();

        // 원래 색상으로 복구
        if (spriteRenderer != null)
        {
            spriteRenderer.color = originalColor;
        }
    }
}
