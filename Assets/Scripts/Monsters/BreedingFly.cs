using UnityEngine;

public abstract class BreedingFly : MonsterBase
{
    [Header("Breeding Settings")]
    [SerializeField] private float breedingInterval = 10f;

    private const float Birth = 0.32f;
    private const float Duration = 0.55f;
    private static readonly AnimationCurve Lift = new AnimationCurve(
        new Keyframe(0, 0), new Keyframe(0.15f, 0.25f), new Keyframe(0.25f, 0.25f),
        new Keyframe(Birth, -0.15f), new Keyframe(0.45f, 0.08f), new Keyframe(Duration, 0));
    private static readonly AnimationCurve Width = new AnimationCurve(
        new Keyframe(0, 1), new Keyframe(0.15f, 1.25f), new Keyframe(0.25f, 1.25f),
        new Keyframe(Birth, 0.8f), new Keyframe(0.45f, 1.1f), new Keyframe(Duration, 1));
    private static readonly AnimationCurve Height = new AnimationCurve(
        new Keyframe(0, 1), new Keyframe(0.15f, 0.65f), new Keyframe(0.25f, 0.65f),
        new Keyframe(Birth, 1.4f), new Keyframe(0.45f, 0.85f), new Keyframe(Duration, 1));

    protected virtual bool CanBreed => true;
    protected virtual bool PauseBreedingWhenLocked => false;
    protected abstract FruitFly CreateOffspring(Vector3 position, Vector3 normalScale);

    private float timer;
    private float motionTime = -1f;
    private Vector3 restScale;
    private float liftScale;
    private float appliedLift;

    protected override void Update()
    {
        if (IsDead || GameManager.Paused) return;
        bool locked = MonsterStatus.IsLocked(gameObject);
        if (motionTime < 0f)
        {
            base.Update();
            if (!CanBreed) return;
        }
        if (locked && PauseBreedingWhenLocked) return;

        // 준비 동작을 번식 주기에 포함하고, 반동 중에도 다음 주기는 진행한다.
        float before = timer;
        timer += Time.deltaTime;
        if (motionTime < 0f)
        {
            float start = Mathf.Max(0f, breedingInterval - Birth);
            if (timer < start) return;
            restScale = transform.localScale;
            liftScale = Mathf.Clamp(restScale.y / 0.32f, 1f, 3f);
            motionTime = before - start;
        }

        float previous = motionTime;
        motionTime += Time.deltaTime;
        float lift = locked ? 0f : Lift.Evaluate(motionTime) * liftScale;
        // 트랩이 이동시킨 거리는 유지하고 연출로 더한 높이만 되돌린다.
        Vector2 restPosition = (Vector2)transform.position - Vector2.up * appliedLift;
        Vector2 next = restPosition + Vector2.up * lift;
        ClampToArea(ref next);
        transform.position = new Vector3(next.x, next.y, transform.position.z);
        appliedLift = next.y - restPosition.y;
        transform.localScale = Vector3.Scale(restScale,
            new Vector3(Width.Evaluate(motionTime), Height.Evaluate(motionTime), 1f));

        if (previous < Birth && motionTime >= Birth)
        {
            timer = motionTime - Birth;
            Vector2 origin = (Vector2)transform.position + Vector2.down * (0.25f * liftScale);
            ClampToArea(ref origin);
            var child = CreateOffspring(origin, restScale);
            if (child)
            {
                child.PlayBirth(liftScale);
                GameEvents.RaiseMonsterSpawned(child.gameObject);
            }
        }
        if (motionTime >= Duration)
        {
            motionTime = -1f;
            appliedLift = 0f;
            transform.localScale = restScale;
        }
    }
}
