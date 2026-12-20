using UnityEngine;

// 운동화 질주 중 손의 자세를 월드 공간에 복사해 이동 경로에 남긴다.
internal sealed class DashTrail
{
    const int Count = 6;
    const float Interval = 0.04f;
    const float Lifetime = Count * Interval;
    const float MinDistance = 0.08f;
    static readonly Color Tint = new Color(1f, 0.82f, 0.42f, 0.48f);

    readonly SpriteRenderer source;
    readonly SpriteRenderer[] ghosts = new SpriteRenderer[Count];
    readonly float[] born = new float[Count];
    Transform pool;
    Vector3 lastPosition;
    float nextSample;
    int cursor;
    bool tracking;

    public DashTrail(SpriteRenderer source) => this.source = source;

    public void Tick()
    {
        if (GameManager.Paused) return;
        var game = GameManager.Instance;
        if (!source || !source.enabled || !source.gameObject.activeInHierarchy ||
            (game && (game.State != GameState.InGame || game.IsTimeUp)))
        {
            Clear();
            return;
        }

        float now = Time.time;
        if (pool && pool.gameObject.activeSelf) Fade(now);
        if (!MaxLevelEffects.IsDashing)
        {
            tracking = false;
            return;
        }

        Vector3 position = source.transform.position;
        if (!tracking)
        {
            tracking = true;
            lastPosition = position;
            nextSample = now;
            return;
        }
        if (now < nextSample || (position - lastPosition).sqrMagnitude < MinDistance * MinDistance) return;

        if (!pool) CreatePool();
        pool.gameObject.SetActive(true);
        var ghost = ghosts[cursor];
        ghost.transform.SetPositionAndRotation(position, source.transform.rotation);
        ghost.transform.localScale = source.transform.lossyScale;
        ghost.sprite = source.sprite;
        ghost.flipX = source.flipX;
        ghost.flipY = source.flipY;
        ghost.sortingLayerID = source.sortingLayerID;
        ghost.sortingOrder = source.sortingOrder - 1;
        ghost.color = Tint;
        ghost.enabled = true;
        born[cursor] = now;
        cursor = (cursor + 1) % Count;
        lastPosition = position;
        nextSample = now + Interval;
    }

    void CreatePool()
    {
        pool = new GameObject(source.transform.root.name + " Dash Trail").transform;
        for (int i = 0; i < Count; i++)
        {
            var ghost = new GameObject("Afterimage").AddComponent<SpriteRenderer>();
            ghost.transform.SetParent(pool, false);
            ghost.gameObject.layer = source.gameObject.layer;
            ghost.sharedMaterial = source.sharedMaterial;
            ghost.enabled = false;
            ghosts[i] = ghost;
        }
    }

    void Fade(float now)
    {
        bool visible = false;
        for (int i = 0; i < Count; i++)
        {
            var ghost = ghosts[i];
            if (!ghost.enabled) continue;
            float remaining = 1f - (now - born[i]) / Lifetime;
            if (remaining <= 0f)
            {
                ghost.enabled = false;
                continue;
            }
            visible = true;
            Color color = Tint;
            color.a *= remaining * remaining;
            ghost.color = color;
        }
        if (!visible) pool.gameObject.SetActive(false);
    }

    public void Clear()
    {
        tracking = false;
        if (!pool || !pool.gameObject.activeSelf) return;
        foreach (var ghost in ghosts) ghost.enabled = false;
        pool.gameObject.SetActive(false);
    }

    public void Dispose()
    {
        if (pool) Object.Destroy(pool.gameObject);
    }
}
