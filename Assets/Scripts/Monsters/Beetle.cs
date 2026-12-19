using UnityEngine;

public class Beetle : MonsterBase
{
    [Header("Shell Settings")]
    [SerializeField] private float damagedMoveSpeed = 2.4f;
    [SerializeField] private float speedBoostDuration = 2f;

    private bool isShellBroken = false;
    private float speedBoostTimer = 0f;

    protected override void Awake()
    {
        maxHealth = 2;
        moveSpeed = 1.2f;
        scoreValue = 200;
        directionChangeInterval = 2f;

        base.Awake();
    }

    protected override void Update()
    {
        base.Update();

        if (!isShellBroken)
            return;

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
        if (CurrentHealth <= 0)
            return;

        bool isFirstHit = CurrentHealth == 2;

        base.TakeDamage(damage);

        if (isFirstHit && CurrentHealth > 0)
        {
            BreakShell();
        }
    }

    private void BreakShell()
    {
        isShellBroken = true;
        speedBoostTimer = 0f;
        moveSpeed = damagedMoveSpeed;
    }
}
