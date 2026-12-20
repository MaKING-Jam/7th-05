using UnityEngine;

public class Cockroach : MonsterBase
{
    [Header("Hand Detection")]
    [SerializeField] private float detectionRadius = 1.2f;

    [Header("Escape Settings")]
    [SerializeField] private float escapeSpeed = 7f;
    [SerializeField] private float escapeDuration = 0.7f;
    [SerializeField] private float escapeCooldown = 1.5f;

    private bool isEscaping = false;
    private Vector2 escapeDirection;

    private float escapeTimer = 0f;
    private float cooldownTimer = 0f;

    protected override void Awake()
    {
        base.Awake();
    }

    protected override void Update()
    {
        base.Update();

        // 죽은 바퀴벌레는 추가 행동을 하지 않음
        if (IsDead) return;

        if (isEscaping)
        {
            escapeTimer += Time.deltaTime;

            if (escapeTimer >= escapeDuration)
            {
                EndEscape();
            }

            return;
        }

        if (cooldownTimer > 0f)
        {
            cooldownTimer -= Time.deltaTime;
            return;
        }

        CheckHands();
    }

    protected override void Move()
    {
        if (isEscaping)
        {
            MoveDuringEscape();
        }
        else
        {
            base.Move();
        }
    }

    private void CheckHands()
    {
        // 가장 가까운 손 탐색
        IHand hand = HandRegistry.Nearest(transform.position);

        if (hand != null &&
            Vector2.Distance(transform.position, hand.Position) <= detectionRadius)
        {
            StartEscape(hand.Position);
        }
    }

    private void StartEscape(Vector2 handPosition)
    {
        Vector2 awayDirection =
            (Vector2)transform.position - handPosition;

        if (awayDirection.sqrMagnitude < 0.0001f)
        {
            awayDirection = Random.insideUnitCircle.normalized;
        }

        escapeDirection = awayDirection.normalized;

        isEscaping = true;
        escapeTimer = 0f;
    }

    private void MoveDuringEscape()
    {
        Vector2 nextPosition =
            (Vector2)transform.position
            + escapeDirection * escapeSpeed * Time.deltaTime;

        // [김유나] 화면 밖·타이머 자리로 나가지 않게 (예전엔 movementArea 가 없으면 검사 안 함)
        if (ClampToArea(ref nextPosition))
        {
            transform.position = nextPosition;
            EndEscape();
            return;
        }

        transform.position = nextPosition;
    }

    private void EndEscape()
    {
        isEscaping = false;
        escapeTimer = 0f;
        cooldownTimer = escapeCooldown;
    }
}
