using UnityEngine;

/// <summary>
/// 몬스터 공통 기반 (선택 사항 — 조혜민 몬스터가 상속해서 쓰면 웨이브/아이템과 바로 연결됨).
/// 기획서 기본 규칙 구현: 체력, 처치 점수, 자유 비행, 주기적으로 -90°~90° 방향 전환, 경계에서 방향 반전,
/// 트랩/거미줄 이동 정지. 특수 능력은 상속해서 OnHit / Tick / Die 오버라이드.
/// Collider2D (Is Trigger) 필요.
/// </summary>
public class MonsterBase : MonoBehaviour, IDamageable
{
    [Header("기본 스탯 (100PPU: 180px/s = 1.8)")]
    [SerializeField] protected MonsterType type = MonsterType.Mosquito;
    [SerializeField] protected int maxHp = 1;
    [SerializeField] protected float moveSpeed = 1.8f;
    [SerializeField] protected int score = 100;
    [Tooltip("방향 전환 주기(초)")]
    [SerializeField] protected float turnInterval = 1.5f;

    public MonsterType Type => type;
    public int Hp { get; protected set; }
    public bool IsDead { get; protected set; }
    /// 이동 속도 배율 (딱정벌레 등껍질 파손 2배 등)
    public float SpeedMultiplier { get; set; } = 1f;
    /// false 면 처치해도 점수 0 (번식 초파리)
    public bool GivesScore { get; set; } = true;

    protected Vector2 direction;
    protected float turnTimer;
    MonsterStatus status;

    protected virtual void Awake()
    {
        Hp = maxHp;
        status = MonsterStatus.GetOrAdd(gameObject);
    }

    protected virtual void Start()
    {
        direction = Random.insideUnitCircle.normalized;
        if (direction == Vector2.zero) direction = Vector2.right;
        turnTimer = turnInterval;
    }

    protected virtual void Update()
    {
        if (IsDead) return;
        Tick();
        if (status.MovementLocked) return;
        Move();
    }

    /// 매 프레임 (이동 정지 중에도 호출). 특수 능력 타이머 등
    protected virtual void Tick() { }

    protected virtual void Move()
    {
        turnTimer -= Time.deltaTime;
        if (turnTimer <= 0f)
        {
            turnTimer = turnInterval;
            direction = Rotate(direction, Random.Range(-90f, 90f));
        }

        Vector2 p = (Vector2)transform.position + direction * moveSpeed * SpeedMultiplier * Time.deltaTime;
        Rect area = PlayRect;
        if (p.x < area.xMin || p.x > area.xMax) direction.x = -direction.x;
        if (p.y < area.yMin || p.y > area.yMax) direction.y = -direction.y;
        p.x = Mathf.Clamp(p.x, area.xMin, area.xMax);
        p.y = Mathf.Clamp(p.y, area.yMin, area.yMax);
        transform.position = p;
    }

    public virtual void TakeDamage(int amount, DamageSource source)
    {
        if (IsDead) return;
        Hp -= amount;
        OnHit(source);
        if (Hp <= 0) Die(source);
    }

    /// 피격 시 (딱정벌레 등껍질 파손 등)
    protected virtual void OnHit(DamageSource source) { }

    protected virtual void Die(DamageSource source)
    {
        IsDead = true;
        GameEvents.RaiseMonsterKilled(gameObject, GivesScore ? score : 0);
        Destroy(gameObject); // 처치 애니메이션이 있으면 오버라이드해서 지연 삭제
    }

    protected static Rect PlayRect =>
        WaveManager.Instance != null ? WaveManager.Instance.PlayRect : new Rect(-8.5f, -4.5f, 17f, 9f);

    protected static Vector2 Rotate(Vector2 v, float degrees)
    {
        float r = degrees * Mathf.Deg2Rad;
        float c = Mathf.Cos(r), s = Mathf.Sin(r);
        return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
    }
}
