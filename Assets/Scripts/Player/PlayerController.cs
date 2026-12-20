using UnityEngine;

/// [통합 메모 - 김유나] IHand 구현 추가: HandRegistry 등록(말벌 돌진 대상, 아이템 위치),
/// 이동 속도 = PlayerStats.HandSpeed (운동화), 크기 = PlayerStats.HandScale (왕장갑), Stun(초) 동안 이동/박수 불가.
public class PlayerController : MonoBehaviour, IHand
{
    [Header("Movement Settings")]
    [Tooltip("기본 이동 속도. 실제 속도는 PlayerStats.HandSpeed (운동화 강화 반영)")]
    [SerializeField] private float moveSpeed = 5f;

    [Header("Hand")]
    [Tooltip("왼손이면 체크 (P1 = 왼손)")]
    [SerializeField] private bool isLeft = true;

    [Header("References")]
    [SerializeField] private Transform palmPoint;
    [SerializeField] private Animator animator;

    [Header("Stun")]
    [SerializeField] private AudioClip stunSound;
    [SerializeField] private ParticleSystem stunEffectPrefab;
    private ParticleSystem stunEffect;
    [SerializeField] private float stunImmuneTime = 1f; // [김유나] 기절 끝난 뒤 무적 시간
    private float immuneUntil;
    public Animator Animator => animator;
    public bool IsMovementLocked { get; private set; }
    public Vector2 PalmPointPosition => palmPoint != null ? (Vector2)palmPoint.position : (Vector2)transform.position;
    private PlayerInput input;
    private DashTrail dashTrail;

    private Vector3 baseScale;
    private float stunTimer;

    public bool IsLeft => isLeft;
    public Vector2 Position => PalmPointPosition;
    public bool IsStunned => stunTimer > 0f;
    public bool IsImmune => Time.time < immuneUntil;

    private void Awake()
    {
        input = GetComponent<PlayerInput>();
        baseScale = transform.localScale;
        if (animator && animator.TryGetComponent<SpriteRenderer>(out var visual))
            dashTrail = new DashTrail(visual);
    }

    private void LateUpdate() => dashTrail?.Tick();
    private void OnDestroy() => dashTrail?.Dispose();

    private void OnEnable() => HandRegistry.Register(this);
    private void OnDisable()
    {
        HandRegistry.Unregister(this);
        dashTrail?.Clear();
        EndStun();
    }

    public void Stun(float seconds)
    {
        if (seconds <= 0f || MaxLevelEffects.IsDashing || IsImmune || IsStunned) return; // [김유나] 기절 중 추가 피격은 무시 (연장 안 됨)
        stunTimer = seconds;

        SfxManager.PlayClip(stunSound);
        if (!stunEffectPrefab) return;
        stunEffect = Instantiate(stunEffectPrefab, palmPoint ? palmPoint : transform, false);
        stunEffect.transform.localPosition = Vector3.zero;
        foreach (var particles in stunEffect.GetComponentsInChildren<ParticleSystemRenderer>(true))
            particles.sortingOrder += 5;
        stunEffect.Play(true);
    }

    private void EndStun()
    {
        stunTimer = 0f;
        if (stunEffect) Destroy(stunEffect.gameObject);
        stunEffect = null;
    }

    private void Update()
    {
        if (GameManager.Paused) return;
        if (IsStunned)
        {
            stunTimer -= Time.deltaTime;
            if (!IsStunned) { EndStun(); immuneUntil = Time.time + stunImmuneTime; }
        }
        transform.localScale = baseScale * PlayerStats.HandScale * MaxLevelEffects.HandScaleMultiplier;
        if (IsStunned || IsMovementLocked || TempRankingGUI.IsTyping) return; // [김유나] 이름 입력 중엔 손 안 움직임
        Move();
    }

    public void SetMovementLocked(bool locked) => IsMovementLocked = locked;

    private void Move()
    {
        float speed = (PlayerStats.Instance != null ? PlayerStats.HandSpeed : moveSpeed) * MaxLevelEffects.SpeedMultiplier;
        Vector2 move = input.MoveInput * speed * Time.deltaTime;
        transform.Translate(move.x, move.y, 0);

        // 화면 밖으로 못 나가게 (1920x1080, 100PPU → 19.2 x 10.8)
        Vector3 p = transform.position;
        p.x = Mathf.Clamp(p.x, -9.6f, 9.6f);
        p.y = Mathf.Clamp(p.y, -5.4f, 5.4f);
        p.y = WaveManager.PushOutOfNoEntry(p).y; // [김유나] 타이머 UI 자리는 못 들어감
        transform.position = p;
    }
}
