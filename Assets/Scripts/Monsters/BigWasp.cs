using UnityEngine;

public class BigWasp : MonsterBase
{
    [Header("Attack Settings")]
    [SerializeField] private float attackInterval = 3f;
    [SerializeField] private float warningDuration = 0.5f;
    [SerializeField] private float dashSpeed = 6f;
    [SerializeField] private float dashDuration = 0.5f;
    [SerializeField] private float handHitRadius = 0.7f;
    [SerializeField] private float stunDuration = 2f;

    [Header("Visual Settings")]
    [SerializeField] private SpriteRenderer spriteRenderer;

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

    private Color originalColor;

    protected override void Awake()
    {
        maxHealth = 5;
        moveSpeed = 2.4f;
        scoreValue = 700;
        directionChangeInterval = 1f;

        base.Awake();

        // SpriteRenderer 연결 및 원래 색상 저장
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        if (spriteRenderer != null)
        {
            originalColor = spriteRenderer.color;
        }

        // 일반 말벌보다 3배 크게 설정
        transform.localScale = Vector3.one * 3f;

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

        Bounds bounds = MovementBounds;

        float minX = bounds.min.x + edgePadding;
        float maxX = bounds.max.x - edgePadding;
        float minY = bounds.min.y + edgePadding;
        float maxY = bounds.max.y - edgePadding;

        bool hitBoundary =
            nextPosition.x < minX ||
            nextPosition.x > maxX ||
            nextPosition.y < minY ||
            nextPosition.y > maxY;

        if (hitBoundary)
        {
            nextPosition.x = Mathf.Clamp(nextPosition.x, minX, maxX);
            nextPosition.y = Mathf.Clamp(nextPosition.y, minY, maxY);

            transform.position = nextPosition;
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

        // 원래 색상으로 복구
        if (spriteRenderer != null)
        {
            spriteRenderer.color = originalColor;
        }
    }
}
