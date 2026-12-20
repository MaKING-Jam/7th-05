using UnityEngine;

// 본체의 충돌 범위와 처치 시점을 유지하기 위해 스프라이트만 따로 변형한다.
[RequireComponent(typeof(SpriteRenderer))]
public sealed class MonsterHitVisual : MonoBehaviour
{
    // 빠르게 누르고 잠깐 유지한 뒤 반동을 두 번 줄여 원래 크기로 복귀한다.
    static readonly AnimationCurve Punch = new AnimationCurve(
        new Keyframe(0f, 0f, 0f, 44f),
        new Keyframe(0.04f, 1f),
        new Keyframe(0.065f, 1f),
        new Keyframe(0.13f, -0.32f),
        new Keyframe(0.18f, 0.1f),
        new Keyframe(0.24f, 0f));

    SpriteRenderer body, visual;
    Material flash, original;
    Vector3 scale;
    Color tint;
    float started;
    bool lethal;

    public void Play(SpriteRenderer source, Material white, bool killed)
    {
        body = source;
        body.forceRenderingOff = true;
        visual = GetComponent<SpriteRenderer>();
        gameObject.layer = body.gameObject.layer;
        visual.sortingLayerID = body.sortingLayerID;
        visual.sortingOrder = body.sortingOrder;
        original = body.sharedMaterial;
        flash = white;
        lethal = killed;
        started = Time.time;
        CopyPose();
        Draw(0f);
    }

    void CopyPose()
    {
        transform.SetPositionAndRotation(body.transform.position, body.transform.rotation);
        scale = body.transform.lossyScale;
        visual.sprite = body.sprite;
        visual.flipX = body.flipX;
        visual.flipY = body.flipY;
        tint = body.color;
    }

    void LateUpdate()
    {
        float elapsed = Time.time - started;
        if (elapsed >= (lethal ? 0.12f : 0.24f) || (!lethal && (!body || !body.gameObject.activeInHierarchy)))
        {
            if (body) body.forceRenderingOff = false;
            visual.enabled = false;
            Destroy(gameObject);
            return;
        }
        if (!lethal) CopyPose();
        Draw(elapsed);
    }

    void Draw(float elapsed)
    {
        float punch = Punch.Evaluate(lethal ? Mathf.Min(elapsed, 0.065f) : elapsed);
        transform.localScale = Vector3.Scale(scale, new Vector3(1f + 0.30f * punch, 1f - 0.35f * punch, 1f));
        visual.sharedMaterial = flash && elapsed < 0.06f ? flash : original;
        Color color = tint;
        if (lethal) color.a *= 1f - Mathf.InverseLerp(0.065f, 0.12f, elapsed);
        visual.color = color;
    }
}
