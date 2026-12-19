using System;
using UnityEngine;

public abstract class MonsterBase : MonoBehaviour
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
    }

    protected virtual void Update()
    {
        if (isDead)
            return;

        Move();
        UpdateDirectionChange();
    }

    // 몬스터 이동
    protected virtual void Move()
    {
        transform.position +=
            (Vector3)(moveDirection * moveSpeed * Time.deltaTime);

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

    // 플레이 영역 경계 확인 및 방향 반전
    private void CheckBoundary()
    {
        if (movementArea == null)
            return;

        Bounds bounds = movementArea.bounds;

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
    }

    // 몬스터 사망 처리
    protected virtual void Die()
    {
        if (isDead)
            return;

        isDead = true;

        Died?.Invoke(this);

        Destroy(gameObject);
    }
}
