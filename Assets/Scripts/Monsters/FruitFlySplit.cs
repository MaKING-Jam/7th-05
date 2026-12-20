using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public sealed class FruitFlySplit : MonoBehaviour
{
    public static event System.Action Burst;
    const float ImpactEnd = 0.08f;
    const float ShakeStart = 0.35f;
    const float BurstTime = 0.55f;
    const int Count = 5;

    SpriteRenderer visual;
    FruitFly prefab;
    Vector3 center, normalScale;
    float started;

    public void Begin(SpriteRenderer source, FruitFly child, Vector3 scale)
    {
        prefab = child;
        normalScale = scale;
        center = source.transform.position;
        transform.SetPositionAndRotation(center, source.transform.rotation);
        gameObject.layer = source.gameObject.layer;
        visual = GetComponent<SpriteRenderer>();
        visual.sprite = source.sprite;
        visual.sharedMaterial = source.sharedMaterial;
        visual.color = source.color;
        visual.flipX = source.flipX;
        visual.flipY = source.flipY;
        visual.sortingLayerID = source.sortingLayerID;
        visual.sortingOrder = source.sortingOrder;
        visual.enabled = false; // 처음에는 기존 피격 플래시가 보인다.
        started = Time.time;
        SfxManager.Play("item_use", 0.65f);
    }

    void Update()
    {
        if (GameManager.Paused) return;
        float t = Time.time - started;
        if (t < ImpactEnd) return;
        if (t >= BurstTime)
        {
            Release();
            enabled = false;
            Destroy(gameObject);
            return;
        }

        visual.enabled = true;
        float grow = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(ImpactEnd, ShakeStart, t));
        float shake = Mathf.InverseLerp(ShakeStart, BurstTime, t);
        float wobble = 0.045f * Mathf.Sin(t * 52f) + 0.08f * shake * Mathf.Sin(t * 113f);
        float width = Mathf.Lerp(1.30f, 1.50f, grow) + wobble;
        float height = Mathf.Lerp(0.65f, 1.50f, grow) - wobble;
        transform.localScale = Vector3.Scale(normalScale, new Vector3(width, height, 1f));
        transform.position = center + new Vector3(Mathf.Sin(t * 141f), Mathf.Cos(t * 109f)) * (0.09f * shake);
    }

    void Release()
    {
        visual.enabled = false;
        if (WaveManager.Instance) WaveManager.Instance.PlayDeathEffect(center, 1.5f);
        SfxManager.Play("boss_kill");
        Burst?.Invoke();
        float start = Random.Range(0f, 360f);
        for (int i = 0; i < Count; i++)
        {
            float angle = (start + i * (360f / Count) + Random.Range(-6f, 6f)) * Mathf.Deg2Rad;
            Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            var child = Instantiate(prefab, center, Quaternion.identity);
            child.PlaySplit(direction * Random.Range(1.6f, 2.2f));
            GameEvents.RaiseMonsterSpawned(child.gameObject);
        }
    }
}
