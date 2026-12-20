using UnityEngine;

/// 거미줄: 반경 안 몬스터 이동 정지 (지속 중 들어오는 몬스터도)
public class WebEffect : LockingFieldEffect
{
    float radius, timeLeft;

    public void Init(float radius, float duration)
    {
        this.radius = radius;
        timeLeft = duration;

        // Web.png의 보이는 그림(위아래 투명 여백 제외, 높이의 85%)을 판정 지름에 맞춘다.
        if (TryGetComponent<SpriteRenderer>(out var visual) && visual.sprite)
        {
            const float VisibleHeight = 870f / 1024f; // [김유나] web.png 알파 bbox 높이 / 전체 높이
            float scale = 2f * radius / (visual.sprite.bounds.size.y * VisibleHeight);
            visual.transform.localScale = new Vector3(scale, scale, 1f);
        }
    }

    void Update()
    {
        timeLeft -= Time.deltaTime;
        if (timeLeft <= 0f) { Destroy(gameObject); return; }
        LockInRadius(radius, true); // [김유나] 몸 중심이 그림 안에 들어와야 걸림 (트랩은 기존대로 넓게)
    }

}
