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
        PlayExplosion(explosionPrefab, center, 1f);
        ClapUtility.DamageInRadius(center, radius, damage, DamageSource.Bomb);
        SfxManager.Play("bomb_explode");
        Destroy(gameObject);
    }

    public static void PlayExplosion(ParticleSystem prefab, Vector2 center, float scale)
    {
        if (!prefab) return;
        // CFXR이 재생 후 정리한다. 원본 프리팹과 폭탄의 크기는 그대로 둔다.
        var explosion = Instantiate(prefab, center, prefab.transform.rotation);
        explosion.transform.localScale *= scale;
        foreach (var particles in explosion.GetComponentsInChildren<ParticleSystemRenderer>(true))
            particles.sortingOrder += 1;
    }
}
