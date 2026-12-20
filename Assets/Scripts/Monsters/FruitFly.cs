using UnityEngine;

public class FruitFly : BreedingFly
{
    [SerializeField] private float offspringScale = 0.6f;

    private static readonly AnimationCurve Growth = new AnimationCurve(
        new Keyframe(0f, 0.25f), new Keyframe(0.14f, 1.18f),
        new Keyframe(0.22f, 0.92f), new Keyframe(0.30f, 1f));
    private bool canBreed = true;
    protected override bool CanBreed => canBreed;
    public bool IsNewborn { get; private set; }
    public bool IsSplitting { get; private set; }
    private Vector3 birthScale;
    private Vector2 launch;
    private float birthTime;

    protected override FruitFly CreateOffspring(Vector3 position, Vector3 normalScale)
    {
        canBreed = false;
        var child = Instantiate(this, position, transform.rotation);
        // 어미의 출산 순간 늘어난 크기를 물려받지 않는다.
        child.transform.localScale = normalScale * offspringScale;
        child.InitializeSpecialOffspring(0);
        return child;
    }

    public void PlayBirth(float parentSize)
    {
        float side = Random.value < 0.5f ? -1f : 1f;
        StartLaunch(new Vector2(side * 0.42f, -0.55f) * Mathf.Sqrt(parentSize));
    }

    public void PlaySplit(Vector2 displacement)
    {
        // 사망 분열로 나온 초파리는 번식과 점수 지급이 가능한 일반 몬스터다.
        IsSplitting = true;
        moveDirection = displacement.normalized;
        StartLaunch(displacement);
    }

    private void StartLaunch(Vector2 displacement)
    {
        birthTime = 0f;
        IsNewborn = true;
        birthScale = transform.localScale;
        transform.localScale = birthScale * Growth.Evaluate(0f);
        launch = displacement;
    }

    protected override void Update()
    {
        if (!IsNewborn)
        {
            base.Update();
            return;
        }
        if (IsDead || GameManager.Paused) return;

        float previous = birthTime;
        birthTime += Time.deltaTime * (IsSplitting ? 0.30f / 0.35f : 1f);
        transform.localScale = birthScale * Growth.Evaluate(birthTime);
        if (!MonsterStatus.IsLocked(gameObject))
        {
            Vector2 target = (Vector2)transform.position + (BirthOffset(birthTime) - BirthOffset(previous));
            Vector2 next = target;
            if (ClampToArea(ref next) && IsSplitting)
            {
                // 벽에 붙지 않도록 남은 이동량과 이후 비행 방향을 안쪽으로 반사한다.
                if (next.x != target.x) launch.x = -launch.x;
                if (next.y != target.y) launch.y = -launch.y;
                moveDirection = launch.normalized;
                next += next - target;
                ClampToArea(ref next);
            }
            transform.position = new Vector3(next.x, next.y, transform.position.z);
        }
        if (birthTime >= 0.30f) IsNewborn = IsSplitting = false;
    }

    private Vector2 BirthOffset(float t)
    {
        float progress = Mathf.Clamp01(t / 0.30f);
        if (IsSplitting) return launch * (1f - Mathf.Pow(1f - progress, 3f));
        return launch * (1f - (1f - progress) * (1f - progress))
            + Vector2.down * (0.18f * Mathf.Sin(Mathf.PI * progress));
    }

    public void InitializeSpecialOffspring(int points)
    {
        canBreed = false;
        scoreValue = points;
        GivesScore = points > 0;
    }
}
