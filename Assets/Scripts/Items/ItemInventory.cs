using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 오브젝트 생성형 아이템(트랩/거미줄/폭탄) 보유 개수 + 사용.
/// 기획: 1=트랩, 2=거미줄, 3=폭탄 (P1, P2 같은 키). 남은 개수는 다음 웨이브에도 유지.
/// 사용 위치: 두 손의 중점 (손이 없으면 플레이 영역 중앙).
/// UI 는 GameEvents.ItemCountChanged 구독 또는 ItemInventory.Instance.GetCount(type).
/// </summary>
public class ItemInventory : MonoBehaviour
{
    public static ItemInventory Instance { get; private set; }

    [Header("키")]
    [SerializeField] KeyCode trapKey = KeyCode.Alpha1;
    [SerializeField] KeyCode webKey = KeyCode.Alpha2;
    [SerializeField] KeyCode bombKey = KeyCode.Alpha3;

    [Header("트랩 (300px, 150px/s, 5초)")]
    [SerializeField] float trapRadius = 3f;
    [SerializeField] float trapPullSpeed = 1.5f;
    [SerializeField] float trapDuration = 5f;
    [SerializeField] GameObject trapVisualPrefab;

    [Header("거미줄 (150px, 5초)")]
    [SerializeField] float webRadius = 1.5f;
    [SerializeField] float webDuration = 5f;
    [SerializeField] GameObject webVisualPrefab;

    [Header("폭탄 (200px, 2초 후 폭발, 피해 1)")]
    [SerializeField] float bombRadius = 2f;
    [SerializeField] float bombDelay = 2f;
    [SerializeField] int bombDamage = 1;
    [SerializeField] GameObject bombVisualPrefab;

    readonly Dictionary<ConsumableType, int> counts = new Dictionary<ConsumableType, int>();
    int stateChangedFrame = -1;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
    }

    void OnEnable() => GameEvents.StateChanged += HandleStateChanged;
    void OnDisable() => GameEvents.StateChanged -= HandleStateChanged;

    void HandleStateChanged(GameState prev, GameState next) => stateChangedFrame = Time.frameCount;

    public int GetCount(ConsumableType type) => counts.TryGetValue(type, out var n) ? n : 0;

    public void ResetAll()
    {
        counts.Clear();
        foreach (ConsumableType t in System.Enum.GetValues(typeof(ConsumableType)))
            GameEvents.RaiseItemCountChanged(t, 0);
    }

    public void Add(ConsumableType type, int amount)
    {
        counts[type] = GetCount(type) + amount;
        GameEvents.RaiseItemCountChanged(type, counts[type]);
    }

    void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null || gm.State != GameState.InGame) return;
        if (Time.frameCount == stateChangedFrame) return; // 아이템 선택 키가 같은 프레임에 사용으로 이어지지 않게

        if (Input.GetKeyDown(trapKey)) TryUse(ConsumableType.Trap);
        if (Input.GetKeyDown(webKey)) TryUse(ConsumableType.Web);
        if (Input.GetKeyDown(bombKey)) TryUse(ConsumableType.Bomb);
    }

    public bool TryUse(ConsumableType type)
    {
        return TryUse(type, HandRegistry.Midpoint(PlayCenter()));
    }

    public bool TryUse(ConsumableType type, Vector2 position)
    {
        if (GetCount(type) <= 0) return false;
        counts[type]--;
        GameEvents.RaiseItemCountChanged(type, counts[type]);

        switch (type)
        {
            case ConsumableType.Trap:
                Create<TrapEffect>("Trap", position, trapVisualPrefab, trapRadius).Init(trapRadius, trapPullSpeed, trapDuration);
                break;
            case ConsumableType.Web:
                Create<WebEffect>("Web", position, webVisualPrefab, webRadius).Init(webRadius, webDuration);
                break;
            case ConsumableType.Bomb:
                Create<BombEffect>("Bomb", position, bombVisualPrefab, bombRadius).Init(bombRadius, bombDelay, bombDamage);
                break;
        }
        GameEvents.RaiseItemUsed(type, position);
        return true;
    }

    T Create<T>(string name, Vector2 pos, GameObject visualPrefab, float radius) where T : FieldEffect
    {
        GameObject go = visualPrefab != null ? Instantiate(visualPrefab, pos, Quaternion.identity) : new GameObject(name);
        go.transform.position = pos;
        var fx = go.GetComponent<T>();
        if (fx == null) fx = go.AddComponent<T>();
        if (visualPrefab == null) fx.DrawCircle(radius);
        return fx;
    }

    static Vector2 PlayCenter() => WaveManager.Instance != null ? WaveManager.Instance.PlayRect.center : Vector2.zero;
}
