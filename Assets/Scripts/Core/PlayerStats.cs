using System.Collections.Generic;
using UnityEngine;

public enum StatType
{
    ClapCooldown,     // 박수 쿨타임(초)            기본 1.0  / 에너지 드링크 -0.15 ×3
    ClapRange,        // 박수 공격 반경(유닛)        기본 0.9 (90px)
    TimingWindow,     // 두 손 입력 허용 시간차(초)   기본 0.3  / 커플링 +0.05 ×3
    HandSpeed,        // 손 이동 속도(유닛/초)       기본 5 (500px/s)
    ScoreMultiplier,  // 처치 점수 배율             기본 1.0  / 트로피 +0.2 ×5
    BonusTime,        // 웨이브 제한시간 추가(초)     기본 0 (현재 기획엔 없음)
    MaxHandDistance,  // 박수 가능한 두 손 최대 거리   기본 1.6 (160px) / +0.4 ×3
}

public enum ModifierType
{
    Add,       // 기본값 + value
    Multiply,  // 기본값 × value
}

/// <summary>
/// 강화 아이템이 바꾸는 능력치 (두 플레이어 공용).
/// 다른 스크립트는 PlayerStats.ClapCooldown 처럼 static 으로 읽기만 하면 됨.
/// 씬에 없어도 기본값으로 동작. 기본값은 Managers 오브젝트의 PlayerStats 에서 조정.
/// </summary>
public class PlayerStats : MonoBehaviour
{
    public static PlayerStats Instance { get; private set; }

    [Header("기본값 (기획서 기준, 100PPU)")]
    [SerializeField] float baseClapCooldown = 1.0f;
    [SerializeField] float baseClapRange = 0.9f;
    [SerializeField] float baseTimingWindow = 0.3f;
    [SerializeField] float baseHandSpeed = 5f;
    [SerializeField] float baseScoreMultiplier = 1f;
    [SerializeField] float baseBonusTime = 0f;
    [SerializeField] float baseMaxHandDistance = 1.6f;

    [Header("한계값")]
    [SerializeField] float minClapCooldown = 0.1f;

    readonly List<UpgradeData> applied = new List<UpgradeData>();
    readonly Dictionary<StatType, float> current = new Dictionary<StatType, float>();

    public static float ClapCooldown => Get(StatType.ClapCooldown, 1f);
    public static float ClapRange => Get(StatType.ClapRange, 0.9f);
    public static float TimingWindow => Get(StatType.TimingWindow, 0.3f);
    public static float HandSpeed => Get(StatType.HandSpeed, 5f);
    public static float ScoreMultiplier => Get(StatType.ScoreMultiplier, 1f);
    public static float BonusTime => Get(StatType.BonusTime, 0f);
    public static float MaxHandDistance => Get(StatType.MaxHandDistance, 1.6f);

    public static IReadOnlyList<UpgradeData> AppliedUpgrades =>
        Instance != null ? Instance.applied : (IReadOnlyList<UpgradeData>)System.Array.Empty<UpgradeData>();

    static float Get(StatType type, float fallback)
    {
        if (Instance == null) return fallback;
        return Instance.current.TryGetValue(type, out var v) ? v : fallback;
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
        Recalculate();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    /// 새 게임 시작 시 GameManager 가 호출
    public void ResetAll()
    {
        applied.Clear();
        Recalculate();
    }

    public void AddUpgrade(UpgradeData upgrade)
    {
        if (upgrade == null) return;
        applied.Add(upgrade);
        Recalculate();
    }

    float BaseOf(StatType t)
    {
        switch (t)
        {
            case StatType.ClapCooldown: return baseClapCooldown;
            case StatType.ClapRange: return baseClapRange;
            case StatType.TimingWindow: return baseTimingWindow;
            case StatType.HandSpeed: return baseHandSpeed;
            case StatType.ScoreMultiplier: return baseScoreMultiplier;
            case StatType.BonusTime: return baseBonusTime;
            case StatType.MaxHandDistance: return baseMaxHandDistance;
        }
        return 0f;
    }

    void Recalculate()
    {
        foreach (StatType t in System.Enum.GetValues(typeof(StatType)))
        {
            float add = 0f, mul = 1f;
            foreach (var u in applied)
            {
                if (u.kind != UpgradeKind.Stat || u.stat != t) continue;
                if (u.modifier == ModifierType.Add) add += u.value;
                else mul *= u.value;
            }
            float v = (BaseOf(t) + add) * mul;
            current[t] = t == StatType.ClapCooldown ? Mathf.Max(minClapCooldown, v) : Mathf.Max(0f, v);
        }
    }
}
