using UnityEngine;

/// 폭탄: delay 초 뒤 반경 안 모든 몬스터에 피해 (DamageSource.Bomb → 콤보/동시처치 점수 제외용)
public class BombEffect : FieldEffect
{
    float radius, timeLeft;
    int damage;
    ParticleSystem explosionPrefab;

    public void Init(float radius, float delay, int damage, ParticleSystem explosionPrefab)
    {
        this.radius = radius;
        timeLeft = delay;
        this.damage = damage;
        this.explosionPrefab = explosionPrefab;
    }

    void Update()
    {
        timeLeft -= Time.deltaTime;
        if (timeLeft > 0f) return;
        Vector2 center = transform.position;
        if (explosionPrefab)
        {
            // 폭탄이 사라진 뒤에도 재생되도록 독립 생성한다. CFXR이 재생 후 정리한다.
            var explosion = Instantiate(explosionPrefab, center, explosionPrefab.transform.rotation);
            foreach (var particles in explosion.GetComponentsInChildren<ParticleSystemRenderer>(true))
                particles.sortingOrder += 1;
        }
        ClapUtility.DamageInRadius(center, radius, damage, DamageSource.Bomb);
        SfxManager.Play("bomb_explode");
        Destroy(gameObject);
    }

    protected override Color CircleColor => new Color(1f, 0.3f, 0.3f);
}
