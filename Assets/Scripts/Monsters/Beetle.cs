using UnityEngine;

public class Beetle : MonsterBase
{
    [Header("Shell Settings")]
    [SerializeField] private float damagedMoveSpeed = 2.4f;
    [SerializeField] private float speedBoostDuration = 2f;

    [Header("Visual Settings")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Color damagedColor = Color.red;

    private bool isShellBroken = false;
    private float speedBoostTimer = 0f;
    private Color originalColor;

    protected override void Awake()
    {
        maxHealth = 2;
        moveSpeed = 1.2f;
        scoreValue = 200;
        directionChangeInterval = 2f;

        base.Awake();

        // SpriteRenderer 연결
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        // 원래 색상 저장
        if (spriteRenderer != null)
        {
            originalColor = spriteRenderer.color;
        }
    }

    protected override void Update()
    {
        base.Update();

        if (IsDead || !isShellBroken) return;

        speedBoostTimer += Time.deltaTime;

        if (speedBoostTimer >= speedBoostDuration)
        {
            moveSpeed = 1.2f;
            isShellBroken = false;
            speedBoostTimer = 0f;
        }
    }

    public override void TakeDamage(int damage)
    {
        if (IsDead) return;

        bool isFirstHit = CurrentHealth == 2;

        base.TakeDamage(damage);

        if (isFirstHit && !IsDead)
        {
            BreakShell();
        }
    }

    private void BreakShell()
    {
        isShellBroken = true;
        speedBoostTimer = 0f;
        moveSpeed = damagedMoveSpeed;

        // 첫 번째 피격 시 색상 변경
        if (spriteRenderer != null)
        {
            spriteRenderer.color = damagedColor;
        }
    }
}
