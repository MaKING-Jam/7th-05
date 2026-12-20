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
    private float baseMoveSpeed;

    protected override void Awake()
    {

        base.Awake();
        baseMoveSpeed = moveSpeed; // 수치는 Beetle.prefab 인스펙터에서

        // SpriteRenderer 연결
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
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
            moveSpeed = baseMoveSpeed;
            isShellBroken = false;
            speedBoostTimer = 0f;
        }
    }

    public override void TakeDamage(int damage)
    {
        if (IsDead) return;

        bool isFirstHit = CurrentHealth == MaxHealth;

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
