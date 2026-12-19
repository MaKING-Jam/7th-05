using UnityEngine;

/// 트랩: 반경 안 몬스터를 중심으로 끌어당김 (끌려가는 동안 원래 이동 패턴 중단)
public class TrapEffect : LockingFieldEffect
{
    float radius, pullSpeed, timeLeft;

    public void Init(float radius, float pullSpeed, float duration)
    {
        this.radius = radius;
        this.pullSpeed = pullSpeed;
        timeLeft = duration;
    }

    void Update()
    {
        timeLeft -= Time.deltaTime;
        if (timeLeft <= 0f) { Destroy(gameObject); return; }

        LockInRadius(radius);
        Vector2 center = transform.position;
        foreach (var s in locked)
        {
            if (s == null) continue;
            s.transform.position = Vector2.MoveTowards(s.transform.position, center, pullSpeed * Time.deltaTime);
        }
    }

    protected override Color CircleColor => new Color(1f, 0.6f, 0.2f);
}
