using UnityEngine;

public class FruitFly : MonsterBase
{
    [Header("Breeding Settings")]
    [SerializeField] private float breedingInterval = 10f;
    [SerializeField] private float offspringScale = 0.6f;

    private float breedingTimer = 0f;
    private bool canBreed = true;

    protected override void Awake()
    {
        maxHealth = 1;
        moveSpeed = 1.5f;
        scoreValue = 100;
        directionChangeInterval = 1f;

        base.Awake();
    }

    protected override void Update()
    {
        base.Update();

        // 죽었거나 이미 번식한 초파리는 번식하지 않음
        if (IsDead || !canBreed)
            return;

        breedingTimer += Time.deltaTime;

        // 생성 후 10초가 지나면 한 번만 번식
        if (breedingTimer >= breedingInterval)
        {
            Breed();
            canBreed = false;
        }
    }

    // 일반 초파리의 일회성 번식
    private void Breed()
    {
        Vector3 spawnPosition = transform.position
            + (Vector3)(Random.insideUnitCircle * 0.3f);

        GameObject child = Instantiate(
            gameObject,
            spawnPosition,
            transform.rotation
        );

        FruitFly childFly = child.GetComponent<FruitFly>();

        if (childFly != null)
        {
            childFly.InitializeOffspring(
                transform.localScale * offspringScale
            );
        }

        GameEvents.RaiseMonsterSpawned(child);
    }

    // 일반 초파리가 낳은 새끼 초기화
    private void InitializeOffspring(Vector3 childScale)
    {
        canBreed = false;
        breedingTimer = 0f;
        scoreValue = 0;
        GivesScore = false;

        transform.localScale = childScale;
    }

    // 대왕초파리가 10초마다 생성하는 초파리 초기화
    public void InitializeSpecialOffspring(int points)
    {
        canBreed = false;
        breedingTimer = 0f;
        scoreValue = points;
        GivesScore = points > 0;
    }
}
