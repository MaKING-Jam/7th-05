using System;
using UnityEngine;

/// <summary>
/// 몬스터 공통 기반 (조혜민).
/// [통합 메모 - 김유나 브랜치에서 추가한 부분]
///  - IDamageable 구현: 박수(ClapUtility)/폭탄이 이 몬스터를 찾아 피해를 줌
///  - 죽을 때 GameEvents.RaiseMonsterKilled → 점수, 웨이브 남은 수 반영
///  - 트랩/거미줄(MonsterStatus)에 걸리면 이동 멈춤
///  - movementArea 가 비어 있으면 WaveManager 의 PlayArea 사용 (프리팹은 씬 오브젝트를 참조할 수 없어서)
///  - Collider2D 가 없으면 자동으로 CircleCollider2D(Trigger) 추가 (박수 판정용)
/// </summary>
public abstract class MonsterBase : MonoBehaviour, IDamageable
{
    [Header("Monster Stats")]
    [SerializeField] protected int maxHealth = 1;
    [SerializeField] protected float moveSpeed = 1.8f;
    [SerializeField] protected int scoreValue = 100;

    [Header("Movement Settings")]
    [SerializeField] protected BoxCollider2D movementArea;
    [SerializeField] protected float directionChangeInterval = 1.5f;
    [SerializeField] protected float edgePadding = 0.2f;

    protected int currentHealth;
    protected Vector2 moveDirection;

    private float directionChangeTimer;
    private bool isDead;

    // 다른 시스템에서 몬스터 사망을 감지할 수 있도록 제공
    public event Action<MonsterBase> Died;

    public int ScoreValue => scoreValue;
    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;

    /// [김유나] 웨이브가 보스 체력을 바꿀 때 사용 (특수 웨이브 재등장마다 대왕 몬스터 체력 증가)
    public void SetMaxHealth(int hp)
    {
        maxHealth = Mathf.Max(1, hp);
        currentHealth = maxHealth;
    }
    public bool IsDead => isDead;
    /// false 면 처치해도 점수 0 (번식으로 생긴 초파리)
    public bool GivesScore { get; set; } = true;
    /// 이동 속도 배율 (딱정벌레 등껍질 파손 2배 등)
    public float SpeedMultiplier { get; set; } = 1f;
    /// 마지막으로 받은 피해 종류 (폭탄 처치는 콤보 제외용)
    public DamageSource LastDamageSource { get; private set; }

    protected virtual void Awake()
    {
        currentHealth = maxHealth;

        // 최초 이동 방향을 무작위로 설정
        moveDirection = UnityEngine.Random.insideUnitCircle.normalized;
        
        if (moveDirection == Vector2.zero)
        {
            moveDirection = Vector2.right;
        }

        directionChangeTimer = 0f;

        // 박수 판정(Physics2D.OverlapCircle)에 걸리려면 콜라이더 필요
        if (GetComponent<Collider2D>() == null)
        {
            var col = gameObject.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
        }
    }

    protected virtual void Update()
    {
        if (isDead)
            return;

        // 트랩/거미줄에 걸려 있으면 이동 정지 (트랩이 직접 끌어당김)
        if (MonsterStatus.IsLocked(gameObject))
            return;

        Move();
        UpdateDirectionChange();
    }

    // 몬스터 이동
    protected virtual void Move()
    {
        transform.position +=
            (Vector3)(moveDirection * moveSpeed * SpeedMultiplier * Time.deltaTime);

        CheckBoundary();
    }

    // 일정 시간마다 이동 방향 변경
    private void UpdateDirectionChange()
    {
        directionChangeTimer += Time.deltaTime;

        if (directionChangeTimer >= directionChangeInterval)
        {
            directionChangeTimer = 0f;
            ChangeDirectionRandomly();
        }
    }

    // 기존 이동 방향을 기준으로 -90~90도 회전
    protected void ChangeDirectionRandomly()
    {
        float randomAngle = UnityEngine.Random.Range(-90f, 90f);

        moveDirection =
            Quaternion.Euler(0f, 0f, randomAngle) * moveDirection;

        moveDirection.Normalize();
    }

    // 이동 영역: movementArea 가 없으면 WaveManager 의 플레이 영역
    protected Bounds MovementBounds
    {
        get
        {
            if (movementArea != null) return movementArea.bounds;
            Rect r = WaveManager.Instance != null ? WaveManager.Instance.PlayRect : new Rect(-8.5f, -4.5f, 17f, 9f);
            return new Bounds(r.center, r.size);
        }
    }

    /// [김유나] 돌진·도망처럼 직접 움직일 때 쓰는 경계 검사.
    /// next 가 플레이 영역 밖이거나 타이머 자리(NoEntryArea)면 안쪽으로 고치고 true
    protected bool ClampToArea(ref Vector2 next)
    {
        Bounds bounds = MovementBounds;
        float minX = bounds.min.x + edgePadding;
        float maxX = bounds.max.x - edgePadding;
        float minY = bounds.min.y + edgePadding;
        float maxY = bounds.max.y - edgePadding;

        bool hit = next.x < minX || next.x > maxX || next.y < minY || next.y > maxY;
        next.x = Mathf.Clamp(next.x, minX, maxX);
        next.y = Mathf.Clamp(next.y, minY, maxY);

        if (WaveManager.NoEntryArea.Contains(next))
        {
            next.y = WaveManager.NoEntryArea.yMin;
            hit = true;
        }
        return hit;
    }

    // 플레이 영역 경계 확인 및 방향 반전
    private void CheckBoundary()
    {
        Bounds bounds = MovementBounds;

        float minX = bounds.min.x + edgePadding;
        float maxX = bounds.max.x - edgePadding;
        float minY = bounds.min.y + edgePadding;
        float maxY = bounds.max.y - edgePadding;

        Vector3 position = transform.position;

        bool hitX = false;
        bool hitY = false;

        if (position.x < minX)
        {
            position.x = minX;
            moveDirection.x = Mathf.Abs(moveDirection.x);
            hitX = true;
        }
        else if (position.x > maxX)
        {
            position.x = maxX;
            moveDirection.x = -Mathf.Abs(moveDirection.x);
            hitX = true;
        }

        if (position.y < minY)
        {
            position.y = minY;
            moveDirection.y = Mathf.Abs(moveDirection.y);
            hitY = true;
        }
        else if (position.y > maxY)
        {
            position.y = maxY;
            moveDirection.y = -Mathf.Abs(moveDirection.y);
            hitY = true;
        }

        // [김유나] 타이머 UI 자리는 못 들어감 → 아래로 튕김
        if (WaveManager.NoEntryArea.Contains(position))
        {
            position.y = WaveManager.NoEntryArea.yMin;
            moveDirection.y = -Mathf.Abs(moveDirection.y);
            hitY = true;
        }

        transform.position = position;

        if (hitX || hitY)
        {
            moveDirection.Normalize();
            ChangeDirectionRandomly();

            // 방향을 무작위로 바꾼 뒤에도 영역 안쪽을 향하도록 보정
            if (hitX && position.x <= minX && moveDirection.x < 0f)
                moveDirection.x *= -1f;

            if (hitX && position.x >= maxX && moveDirection.x > 0f)
                moveDirection.x *= -1f;

            if (hitY && position.y <= minY && moveDirection.y < 0f)
                moveDirection.y *= -1f;

            if (hitY && position.y >= maxY && moveDirection.y > 0f)
                moveDirection.y *= -1f;

            moveDirection.Normalize();
        }
    }

    // 박수/폭탄이 호출 (IDamageable)
    void IDamageable.TakeDamage(int amount, DamageSource source)
    {
        LastDamageSource = source;
        TakeDamage(amount);
    }

    // 외부 공격 시스템에서 호출할 피해 함수
    public virtual void TakeDamage(int damage)
    {
        if (isDead || damage <= 0)
            return;

        currentHealth -= damage;

        if (currentHealth <= 0)
        {
            Die();
        }
        else
        {
            PlayHitPunch(); // [김유나] 한 대로 안 죽는 벌레(딱정벌레·보스) 타격감
        }
    }

    // 맞았을 때 잠깐 찌그러졌다 돌아옴
    private Coroutine hitPunch;
    private Vector3 hitPunchBaseScale;

    private void PlayHitPunch()
    {
        if (!isActiveAndEnabled) return;
        if (hitPunch != null) StopCoroutine(hitPunch);
        else hitPunchBaseScale = transform.localScale;
        hitPunch = StartCoroutine(HitPunchRoutine());
    }

    private System.Collections.IEnumerator HitPunchRoutine()
    {
        const float duration = 0.18f;
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            float k = 1f - t / duration;
            float squash = Mathf.Sin(t / duration * Mathf.PI * 3f) * 0.25f * k;
            transform.localScale = Vector3.Scale(hitPunchBaseScale, new Vector3(1f + squash, 1f - squash, 1f));
            yield return null;
        }
        transform.localScale = hitPunchBaseScale;
        hitPunch = null;
    }

    // 몬스터 사망 처리
    protected virtual void Die()
    {
        if (isDead)
            return;

        isDead = true;

        Died?.Invoke(this);
        GameEvents.RaiseMonsterKilled(gameObject, GivesScore ? scoreValue : 0);

        Destroy(gameObject);
    }
}
