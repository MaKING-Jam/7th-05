using UnityEngine;

/// 폭탄: delay 초 뒤 반경 안 모든 몬스터에 피해 (DamageSource.Bomb → 콤보/동시처치 점수 제외용)
public class BombEffect : FieldEffect
{
    float radius, timeLeft;
    int damage;

    public void Init(float radius, float delay, int damage)
    {
        this.radius = radius;
        timeLeft = delay;
        this.damage = damage;
    }

    void Update()
    {
        timeLeft -= Time.deltaTime;
        if (timeLeft > 0f) return;
        ClapUtility.DamageInRadius(transform.position, radius, damage, DamageSource.Bomb);
        SfxManager.Play("bomb_explode");
        Destroy(gameObject);
    }

    protected override Color CircleColor => new Color(1f, 0.3f, 0.3f);
}
