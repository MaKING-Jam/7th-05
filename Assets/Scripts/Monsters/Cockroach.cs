using UnityEngine;

public class Roach : MonsterBase
{
    [Header("Hand Detection")]
    [SerializeField] private Transform leftHand;
    [SerializeField] private Transform rightHand;
    [SerializeField] private float detectionRadius = 1.2f;

    [Header("Escape Settings")]
    [SerializeField] private float escapeSpeed = 4f;
    [SerializeField] private float escapeDuration = 0.5f;
    [SerializeField] private float escapeCooldown = 3f;

    private bool isEscaping = false;
    private Vector2 escapeDirection;

    private float escapeTimer = 0f;
    private float cooldownTimer = 0f;

    protected override void Awake()
    {
        maxHealth = 1;
        moveSpeed = 1.6f;
        scoreValue = 100;
        directionChangeInterval = 1.5f;

        base.Awake();
    }

    protected override void Update()
    {
        base.Update();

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
        Transform nearestHand = null;
        float nearestDistance = detectionRadius;

        CheckHandDistance(leftHand, ref nearestHand, ref nearestDistance);
        CheckHandDistance(rightHand, ref nearestHand, ref nearestDistance);

        if (nearestHand != null)
        {
            StartEscape(nearestHand);
        }
    }

    private void CheckHandDistance(
        Transform hand,
        ref Transform nearestHand,
        ref float nearestDistance)
    {
        if (hand == null)
            return;

        float distance = Vector2.Distance(
            transform.position,
            hand.position
        );

        if (distance <= nearestDistance)
        {
            nearestDistance = distance;
            nearestHand = hand;
        }
    }

    private void StartEscape(Transform hand)
    {
        Vector2 awayDirection =
            (Vector2)transform.position - (Vector2)hand.position;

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

        if (movementArea != null)
        {
            Bounds bounds = movementArea.bounds;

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
                EndEscape();
                return;
            }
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
