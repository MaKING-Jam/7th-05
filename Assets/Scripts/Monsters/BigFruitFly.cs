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

        // [김유나] 크기는 프리팹 스케일로 (여기서 3배로 덮어쓰면 화면보다 커짐)


        SpawnInitialFlies();
    }

    protected override void Update()
    {
        base.Update();

        if (IsDead || MonsterStatus.IsLocked(gameObject))
            return;

        breedingTimer += Time.deltaTime;

        if (breedingTimer >= breedingInterval)
        {
            breedingTimer = 0f;
            Breed();
        }
    }

    // 보스 등장 시 일반 초파리 3마리 생성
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

    // 10초마다 초파리 1마리 번식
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

    // 대왕초파리 사망 시 초파리 5마리로 분열 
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

                child.InitializeSpecialOffspring(100);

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
