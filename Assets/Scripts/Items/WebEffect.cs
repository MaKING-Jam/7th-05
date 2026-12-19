using UnityEngine;

/// 거미줄: 반경 안 몬스터 이동 정지 (지속 중 들어오는 몬스터도)
public class WebEffect : LockingFieldEffect
{
    float radius, timeLeft;

    public void Init(float radius, float duration)
    {
        this.radius = radius;
        timeLeft = duration;

        // Web.png의 좌우 투명 여백을 제외하고 높이를 판정 지름에 맞춘다.
        if (TryGetComponent<SpriteRenderer>(out var visual) && visual.sprite)
        {
            float scale = 2f * radius / visual.sprite.bounds.size.y;
            visual.transform.localScale = new Vector3(scale, scale, 1f);
        }
    }

    void Update()
    {
        timeLeft -= Time.deltaTime;
        if (timeLeft <= 0f) { Destroy(gameObject); return; }
        LockInRadius(radius);
    }

}
