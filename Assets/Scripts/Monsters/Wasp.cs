using UnityEngine;
using UnityEngine.Events;

public class Wasp : MonsterBase
{
    [Header("Hand References")]
    [SerializeField] private Transform leftHand;
    [SerializeField] private Transform rightHand;

    [Header("Attack Settings")]
    [SerializeField] private float attackInterval = 5f;
    [SerializeField] private float warningDuration = 0.5f;
    [SerializeField] private float dashSpeed = 4.8f;
    [SerializeField] private float maxDashDistance = 2.4f;
    [SerializeField] private float handHitRadius = 0.25f;
    [SerializeField] private float stunDuration = 2f;

    [Header("Hand Stun Events")]
    [SerializeField] private UnityEvent<float> leftHandStunEvent;
    [SerializeField] private UnityEvent<float> rightHandStunEvent;

    private enum AttackState
    {
        Normal,
        Warning,
        Dashing
    }

    private AttackState attackState = AttackState.Normal;

    private float attackTimer = 0f;
    private float warningTimer = 0f;
    private float dashDistance = 0f;

    private Vector2 dashDirection;
    private bool hasHitHand = false;

    protected override void Awake()
    {
        maxHealth = 1;
        moveSpeed = 2.4f;
        scoreValue = 300;
        directionChangeInterval = 1f;

        base.Awake();
    }

    protected override void Update()
    {
        base.Update();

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

    protected override void Move()
    {
        if (attackState == AttackState.Dashing)
        {
            MoveDuringDash();
        }
        else
        {
            base.Move();
        }
    }

    private void UpdateAttackTimer()
    {
        attackTimer += Time.deltaTime;

        if (attackTimer >= attackInterval)
        {
            StartWarning();
        }
    }

    private void StartWarning()
    {
        Transform targetHand = FindNearestHand();

        if (targetHand == null)
            return;

        Vector2 direction =
            (Vector2)targetHand.position - (Vector2)transform.position;

        if (direction.sqrMagnitude < 0.0001f)
            return;

        dashDirection = direction.normalized;

        attackState = AttackState.Warning;
        warningTimer = 0f;
        attackTimer = 0f;
        dashDistance = 0f;
        hasHitHand = false;
    }

    private Transform FindNearestHand()
    {
        Transform nearestHand = null;
        float nearestDistance = float.MaxValue;

        CheckNearestHand(leftHand, ref nearestHand, ref nearestDistance);
        CheckNearestHand(rightHand, ref nearestHand, ref nearestDistance);

        return nearestHand;
    }

    private void CheckNearestHand(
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

        if (distance < nearestDistance)
        {
            nearestDistance = distance;
            nearestHand = hand;
        }
    }

    private void UpdateWarning()
    {
        warningTimer += Time.deltaTime;

        if (warningTimer >= warningDuration)
        {
            attackState = AttackState.Dashing;
            warningTimer = 0f;
        }
    }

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
                EndDash();
                return;
            }
        }

        transform.position = nextPosition;
        dashDistance += moveDistance;

        CheckHandHit();

        if (dashDistance >= maxDashDistance)
        {
            EndDash();
        }
    }

    private void CheckHandHit()
    {
        if (hasHitHand)
            return;

        CheckOneHandHit(leftHand, leftHandStunEvent);
        CheckOneHandHit(rightHand, rightHandStunEvent);
    }

    private void CheckOneHandHit(
        Transform hand,
        UnityEvent<float> stunEvent)
    {
        if (hand == null || hasHitHand)
            return;

        float distance = Vector2.Distance(
            transform.position,
            hand.position
        );

        if (distance <= handHitRadius)
        {
            hasHitHand = true;
            stunEvent?.Invoke(stunDuration);
        }
    }

    private void EndDash()
    {
        attackState = AttackState.Normal;
        dashDistance = 0f;
    }
}
