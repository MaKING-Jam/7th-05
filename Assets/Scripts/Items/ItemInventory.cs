using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 오브젝트 생성형 아이템(트랩/거미줄/폭탄). 기획(노션 12/19 수정본):
///   획득한 아이템은 다음 웨이브에서 처음으로 박수 공격이 발동할 때 자동으로 사용됨 (몬스터 타격 여부 상관 없음).
///   사용 키와 강화 단계 없음. 오브젝트는 그 박수의 두 손 중점에 생성.
/// UI 는 GameEvents.ItemCountChanged(종류, 대기 개수) 구독 또는 ItemInventory.Instance.GetCount(type).
/// 생성 알림은 GameEvents.ItemUsed(종류, 위치).
/// </summary>
public class ItemInventory : MonoBehaviour
{
    public static ItemInventory Instance { get; private set; }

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

    [Header("디버그")]
    [Tooltip("인게임에서 T/Y/U 키로 트랩/거미줄/폭탄을 손 중점에 바로 생성")]
    [SerializeField] bool debugKeys = true;

    readonly List<ConsumableType> pending = new List<ConsumableType>();
    int stateChangedFrame = -1;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
    }

    void OnEnable()
    {
        GameEvents.Clapped += HandleClapped;
        GameEvents.StateChanged += HandleStateChanged;
    }

    void OnDisable()
    {
        GameEvents.Clapped -= HandleClapped;
        GameEvents.StateChanged -= HandleStateChanged;
    }

    // 카드를 고른 박수가 같은 프레임에 아이템 사용으로 이어지지 않게
    void HandleStateChanged(GameState prev, GameState next) => stateChangedFrame = Time.frameCount;

    /// 다음 박수 때 나갈 아이템 개수 (종류별)
    public int GetCount(ConsumableType type)
    {
        int n = 0;
        foreach (var t in pending) if (t == type) n++;
        return n;
    }

    public IReadOnlyList<ConsumableType> Pending => pending;

    public void ResetAll()
    {
        pending.Clear();
        foreach (ConsumableType t in System.Enum.GetValues(typeof(ConsumableType)))
            GameEvents.RaiseItemCountChanged(t, 0);
    }

    public void Add(ConsumableType type, int amount)
    {
        for (int i = 0; i < amount; i++) pending.Add(type);
        GameEvents.RaiseItemCountChanged(type, GetCount(type));
    }

    // 박수 공격이 발동하면 (success = 거리/타이밍 조건 통과) 몬스터를 맞혔는지와 상관없이 대기 아이템 전부 생성
    void HandleClapped(Vector2 pos, bool success)
    {
        if (!success || !IsInGame() || pending.Count == 0) return;
        if (Time.frameCount == stateChangedFrame) return;
        var items = pending.ToArray();
        pending.Clear();
        foreach (var t in items)
        {
            Spawn(t, pos);
            GameEvents.RaiseItemCountChanged(t, 0);
        }
    }

    void Update()
    {
        if (!debugKeys || !IsInGame()) return;
        Vector2 p = HandRegistry.Midpoint(PlayCenter());
        if (Input.GetKeyDown(KeyCode.T)) Spawn(ConsumableType.Trap, p);
        if (Input.GetKeyDown(KeyCode.Y)) Spawn(ConsumableType.Web, p);
        if (Input.GetKeyDown(KeyCode.U)) Spawn(ConsumableType.Bomb, p);
    }

    /// 아이템 오브젝트 생성
    public void Spawn(ConsumableType type, Vector2 position)
    {
        switch (type)
        {
            case ConsumableType.Trap:
                var trap = Create<TrapEffect>("Trap", position, trapVisualPrefab, trapRadius);
                trap.Init(trapRadius, trapPullSpeed, trapDuration);
                break;
            case ConsumableType.Web:
                var web = Create<WebEffect>("Web", position, webVisualPrefab, webRadius);
                web.Init(webRadius, webDuration);
                break;
            case ConsumableType.Bomb:
                var bomb = Create<BombEffect>("Bomb", position, bombVisualPrefab, bombRadius);
                bomb.Init(bombRadius, bombDelay, bombDamage);
                break;
        }
        GameEvents.RaiseItemUsed(type, position);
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

    static bool IsInGame() => GameManager.Instance != null && GameManager.Instance.State == GameState.InGame;

    static Vector2 PlayCenter() => WaveManager.Instance != null ? WaveManager.Instance.PlayRect.center : Vector2.zero;
}
