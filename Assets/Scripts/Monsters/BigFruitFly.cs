using UnityEngine;

public class BigFruitFly : BreedingFly
{
    [Header("Initial Spawn Settings")]
    [SerializeField] private int initialFlyCount = 3;
    [SerializeField] private FruitFly fruitFlyPrefab;

    protected override bool CanBreed => fruitFlyPrefab != null;
    protected override bool PauseBreedingWhenLocked => true;

    private Vector3 normalScale;

    protected override void Awake()
    {
        base.Awake();
        normalScale = transform.lossyScale;

        // [김유나] 머리 위 체력바
        if (GetComponent<BossHealthBar>() == null) gameObject.AddComponent<BossHealthBar>();

        SpawnInitialFlies();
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
    protected override FruitFly CreateOffspring(Vector3 position, Vector3 normalScale)
    {
        var child = Instantiate(fruitFlyPrefab, position, Quaternion.identity);
        child.InitializeSpecialOffspring(0);
        return child;
    }


    public FruitFlySplit Split { get; private set; }

    protected override void Die()
    {
        if (IsDead) return;

        // 처치 이벤트는 박수 판정 안에서 즉시 보낸다. 분열 연출에는 충돌체가 없다.
        var body = GetComponentInChildren<SpriteRenderer>();
        if (fruitFlyPrefab && body)
        {
            var visual = new GameObject("Big Fruit Fly Split");
            Split = visual.AddComponent<FruitFlySplit>();
            Split.Begin(body, fruitFlyPrefab, Vector3.Scale(normalScale, body.transform.localScale));
        }
        base.Die();
    }
}
