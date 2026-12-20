using UnityEngine;

/// <summary>
/// [김유나] 대왕 몬스터 머리 위 체력바 (3차 피드백: 압도감). 대왕 초파리·대왕 말벌이 Awake 에서 자동으로 붙임.
/// 바는 몬스터 자식이 아니라 따로 따라다님 (몬스터 크기·맞을 때 흔들림에 안 휘둘리게).
/// </summary>
[RequireComponent(typeof(MonsterBase))]
public class BossHealthBar : MonoBehaviour
{
    [SerializeField] float height = 0.18f;
    [SerializeField] float gap = 0.15f;
    [SerializeField] Color backColor = new Color(0.1f, 0.05f, 0.05f, 0.85f);
    [SerializeField] Color fillColor = new Color(0.95f, 0.15f, 0.15f, 1f);
    [SerializeField] Color lagColor = new Color(1f, 0.85f, 0.3f, 1f);
    [SerializeField] int sortingOrder = 30;

    static Sprite pixel;

    MonsterBase monster;
    SpriteRenderer body;
    Transform root, fill, lag;
    float width;
    float shown = 1f;    // 빨간 바 비율
    float lagShown = 1f; // 노란 잔상 비율 (천천히 따라 줄어듦)

    static Sprite Pixel
    {
        get
        {
            if (pixel == null)
                pixel = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0f, 0.5f), 4f);
            return pixel;
        }
    }

    void Awake()
    {
        monster = GetComponent<MonsterBase>();
        body = GetComponentInChildren<SpriteRenderer>();
    }

    void Start()
    {
        width = body != null ? Mathf.Clamp(body.bounds.size.x * 0.8f, 1f, 3f) : 1.6f;
        root = new GameObject($"{name} HP").transform;
        MakeBar("Back", backColor, sortingOrder, width + 0.08f, height + 0.08f, -0.04f);
        lag = MakeBar("Lag", lagColor, sortingOrder + 1, width, height, 0f);
        fill = MakeBar("Fill", fillColor, sortingOrder + 2, width, height, 0f);
        LateUpdate();
    }

    Transform MakeBar(string barName, Color color, int order, float w, float h, float x)
    {
        var go = new GameObject(barName);
        go.transform.SetParent(root, false);
        go.transform.localPosition = new Vector3(x, 0f, 0f);
        go.transform.localScale = new Vector3(w, h, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Pixel;
        sr.color = color;
        sr.sortingOrder = order;
        return go.transform;
    }

    void LateUpdate()
    {
        if (root == null || monster == null) return;
        float ratio = monster.MaxHealth > 0 ? Mathf.Clamp01((float)monster.CurrentHealth / monster.MaxHealth) : 0f;
        shown = Mathf.MoveTowards(shown, ratio, Time.deltaTime * 4f);
        lagShown = lagShown > shown ? Mathf.MoveTowards(lagShown, shown, Time.deltaTime * 0.8f) : shown;
        fill.localScale = new Vector3(width * shown, height, 1f);
        lag.localScale = new Vector3(width * lagShown, height, 1f);

        float top = body != null ? body.bounds.max.y : transform.position.y + 1f;
        root.position = new Vector3(transform.position.x - width * 0.5f, top + gap, 0f);
    }

    void OnDestroy()
    {
        if (root != null) Destroy(root.gameObject);
    }
}
