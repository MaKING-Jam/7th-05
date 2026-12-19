using UnityEngine;

/// 거미줄: 반경 안 몬스터 이동 정지 (지속 중 들어오는 몬스터도)
public class WebEffect : LockingFieldEffect
{
    float radius, timeLeft;

    public void Init(float radius, float duration)
    {
        this.radius = radius;
        timeLeft = duration;
    }

    void Update()
    {
        timeLeft -= Time.deltaTime;
        if (timeLeft <= 0f) { Destroy(gameObject); return; }
        LockInRadius(radius);
    }

    protected override Color CircleColor => new Color(0.85f, 0.85f, 1f);
}
