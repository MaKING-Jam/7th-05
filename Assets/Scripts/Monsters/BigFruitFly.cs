using UnityEngine;

public class BigFruitFly : MonsterBase
{
    [Header("Breeding Settings")]
    [SerializeField] private float breedingInterval = 10f;

    [Header("Initial Spawn Settings")]
    [SerializeField] private int initialFlyCount = 3;
    [SerializeField] private FruitFly fruitFlyPrefab;

    private float breedingTimer = 0f;

    protected override void Awake()
    {
        maxHealth = 4;
        moveSpeed = 1.5f;
        scoreValue = 600;
        directionChangeInterval = 1.5f;

        base.Awake();

        transform.localScale = Vector3.one * 3f;

        SpawnInitialFlies();
    }

    protected override void Update()
    {
        base.Update();

        if (IsDead || MonsterStatus.IsLocked(gameObject))
            return;

        // 대왕초파리는 10초마다 계속 번식
        breedingTimer += Time.deltaTime;

        if (breedingTimer >= breedingInterval)
        {
            breedingTimer = 0f;
            Breed();
        }
    }

    // 보스 등장 시 일반 초파리 3마리 생성
    // 생성된 초파리는 각각 한 번 번식 가능
    private void SpawnInitialFlies()
    {
        if (fruitFlyPrefab == null)
        {
            Debug.LogWarning("일반 초파리 Prefab이 연결되지 않았습니다.");
            return;
        }

        for (int i = 0; i < initialFlyCount; i++)
        {
            Vector3 spawnPosition = transform.position
                + (Vector3)(Random.insideUnitCircle * 1f);

            FruitFly fly = Instantiate(
                fruitFlyPrefab,
                spawnPosition,
                Quaternion.identity
            );

            GameEvents.RaiseMonsterSpawned(fly.gameObject);
        }
    }

    // 10초마다 초파리 1마리 생성
    // 생성된 초파리는 번식 불가, 점수 0점
    private void Breed()
    {
        if (fruitFlyPrefab == null)
            return;

        Vector3 spawnPosition = transform.position
            + (Vector3)(Random.insideUnitCircle * 0.3f);

        FruitFly child = Instantiate(
            fruitFlyPrefab,
            spawnPosition,
            Quaternion.identity
        );

        child.InitializeSpecialOffspring(0);

        GameEvents.RaiseMonsterSpawned(child.gameObject);
    }

    // 대왕초파리 사망 시 일반 초파리 5마리로 분열
    // 생성된 초파리는 일반 초파리와 동일하게 동작
    protected override void Die()
    {
        if (IsDead)
            return;

        if (fruitFlyPrefab != null)
        {
            for (int i = 0; i < 5; i++)
            {
                Vector3 spawnPosition = transform.position
                    + (Vector3)(Random.insideUnitCircle * 0.5f);

                FruitFly child = Instantiate(
                    fruitFlyPrefab,
                    spawnPosition,
                    Quaternion.identity
                );

                // 별도 초기화하지 않음
                // 일반 초파리와 동일하게 100점, 한 번 번식 가능

                GameEvents.RaiseMonsterSpawned(child.gameObject);
            }
        }
        else
        {
            Debug.LogWarning("일반 초파리 Prefab이 연결되지 않았습니다.");
        }

        base.Die();
    }
}
