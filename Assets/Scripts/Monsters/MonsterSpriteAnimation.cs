using UnityEngine;

// 루트의 이동, 피격 판정, 번식 모션과 별도로 자식 스프라이트만 교체한다.
[DisallowMultipleComponent, DefaultExecutionOrder(10)]
public sealed class MonsterSpriteAnimation : MonoBehaviour
{
    [System.Serializable]
    public class Frame
    {
        public Sprite sprite;
        [Tooltip("원본 이미지 기준 픽셀 단위. 오른쪽과 위쪽이 양수이며 좌우 반전 시 X도 반전됩니다.")]
        public Vector2 offsetPixels;
        [Tooltip("원본 크기는 X 1, Y 1입니다.")]
        public Vector2 scale = Vector2.one;
    }

    [SerializeField, HideInInspector] SpriteRenderer visual;
    [Tooltip("한 장을 표시하는 시간(초). 0.08이면 두 장을 한 번씩 보여주는 데 0.16초가 걸립니다.")]
    [Min(0.01f)] public float frameInterval = 0.08f;
    public Frame frame1 = new Frame();
    public Frame frame2 = new Frame();

    float phase;
    bool second;
    bool facingRight;

    void OnEnable()
    {
        if (!visual) return;
        // 한꺼번에 생성된 몬스터가 모두 같은 박자로 날지 않도록 시작 시점만 분산한다.
        phase = Mathf.Repeat((GetInstanceID() & 0xffff) * 0.618034f, 2f);
        Apply();
    }

    void LateUpdate()
    {
        if (!visual || GameManager.Paused) return;
        phase = Mathf.Repeat(phase + Time.deltaTime / Mathf.Max(0.01f, frameInterval), 2f);
        if (second != (phase >= 1f) || facingRight != visual.flipX) Apply();
    }

    void Apply()
    {
        second = phase >= 1f;
        facingRight = visual.flipX;
        Frame frame = second && frame2.sprite ? frame2 : frame1;
        if (!frame.sprite) return;
        visual.sprite = frame.sprite;
        Vector2 offset = frame.offsetPixels / frame.sprite.pixelsPerUnit;
        if (facingRight) offset.x = -offset.x;
        visual.transform.localPosition = offset;
        visual.transform.localScale = new Vector3(frame.scale.x, frame.scale.y, 1f);
    }
}
