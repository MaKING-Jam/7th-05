using System.Collections.Generic;
using UnityEngine;

/// 직렬화된 값이 바뀌지 않게 새 능력치는 항상 맨 뒤에 추가
public enum StatType
{
    ClapCooldown,     // 박수 쿨타임(초)            기본 1.0  / 에너지 드링크 -0.15 ×3
    ClapRange,        // 박수 공격 반경(유닛)        기본 0.7 (70px) / 왕장갑 +0.15 ×3
    TimingWindow,     // 두 손 입력 허용 시간차(초)   기본 0.3  / 우정 팔찌 +0.05 ×3
    HandSpeed,        // 손 이동 속도(유닛/초)       기본 5 (500px/s) / 운동화 +0.5 ×3
    ScoreMultiplier,  // 처치 점수 배율             기본 1.0  (트로피는 기획에서 빠짐, 지금은 안 씀)
    BonusTime,        // 웨이브 제한시간 추가(초)     기본 0 (현재 기획엔 없음)
    MaxHandDistance,  // 박수 가능한 두 손 최대 거리   기본 1.6 (160px) / 왕장갑 +0.4 ×3
    HandScale,        // 손 크기 배율               기본 1.0  / 왕장갑 +0.15 ×3 (크기 증가량은 기획 미정, 임시값)
    ClapDamage,       // 박수 공격력                 기본 1    / 파워 장갑 +1 ×2
}

/// 강화 아이템 하나가 주는 능력치 효과 (왕장갑처럼 여러 개 줄 수 있음)
[System.Serializable]
public struct StatEffect
{
    public StatType stat;
    public ModifierType modifier;
    public float value;

    public StatEffect(StatType stat, float value, ModifierType modifier = ModifierType.Add)
    {
        this.stat = stat;
        this.value = value;
        this.modifier = modifier;
    }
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
    [SerializeField] float baseClapRange = 0.7f; // 2차 플테: 대충 쳐도 잡혀서 90px → 70px (혜원 확정 전 임시)
    [SerializeField] float baseTimingWindow = 0.3f;
    [SerializeField] float baseHandSpeed = 5f;
    [SerializeField] float baseScoreMultiplier = 1f;
    [SerializeField] float baseBonusTime = 0f;
    [SerializeField] float baseMaxHandDistance = 1.6f;
    [SerializeField] float baseHandScale = 1f;
    [SerializeField] float baseClapDamage = 1f;

    [Header("한계값")]
    [SerializeField] float minClapCooldown = 0.1f;

    readonly List<UpgradeData> applied = new List<UpgradeData>();
    readonly Dictionary<StatType, float> current = new Dictionary<StatType, float>();

    /// 에너지 드링크 최대 강화 [카페인 99999%] 발동 중이면 0.15초
    public static float ClapCooldown => MaxLevelEffects.CaffeineActive
        ? Mathf.Min(MaxLevelEffects.CaffeineCooldown, Get(StatType.ClapCooldown, 1f))
        : Get(StatType.ClapCooldown, 1f);
    public static float ClapRange => Get(StatType.ClapRange, 0.7f);
    public static float TimingWindow => Get(StatType.TimingWindow, 0.3f);
    public static float HandSpeed => Get(StatType.HandSpeed, 5f);
    public static float ScoreMultiplier => Get(StatType.ScoreMultiplier, 1f);
    public static float BonusTime => Get(StatType.BonusTime, 0f);
    public static float MaxHandDistance => Get(StatType.MaxHandDistance, 1.6f);
    /// 손 스프라이트 크기 배율 (김지선: 손 transform.localScale 에 곱하기)
    public static float HandScale => Get(StatType.HandScale, 1f);
    /// 박수 한 번의 피해량 (파워 장갑)
    public static int ClapDamage => Mathf.Max(1, Mathf.RoundToInt(Get(StatType.ClapDamage, 1f)));

    public static IReadOnlyList<UpgradeData> AppliedUpgrades =>
        Instance != null ? Instance.applied : (IReadOnlyList<UpgradeData>)System.Array.Empty<UpgradeData>();

    /// 이 능력치가 주 효과인 강화 아이템이 최대 단계까지 강화됐는지 (최대 강화 특수 효과용)
    public static bool IsMaxed(StatType primary)
    {
        if (Instance == null) return false;
        UpgradeData data = null;
        int count = 0;
        foreach (var u in Instance.applied)
        {
            if (u == null || u.kind != UpgradeKind.Stat || u.stat != primary) continue;
            data = u;
            count++;
        }
        return data != null && count >= data.maxStacks;
    }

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

    public static event System.Action<UpgradeData> MaxEffectUnlocked;

    public void AddUpgrade(UpgradeData upgrade)
    {
        if (upgrade == null) return;
        bool canUnlock = upgrade.kind == UpgradeKind.Stat && !IsMaxed(upgrade.stat);
        applied.Add(upgrade);
        Recalculate();
        if (canUnlock && IsMaxed(upgrade.stat))
            MaxEffectUnlocked?.Invoke(upgrade);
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
            case StatType.HandScale: return baseHandScale;
            case StatType.ClapDamage: return baseClapDamage;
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
                if (u.kind != UpgradeKind.Stat) continue;
                foreach (var e in u.Effects)
                {
                    if (e.stat != t) continue;
                    if (e.modifier == ModifierType.Add) add += e.value;
                    else mul *= e.value;
                }
            }
            float v = (BaseOf(t) + add) * mul;
            current[t] = t == StatType.ClapCooldown ? Mathf.Max(minClapCooldown, v) : Mathf.Max(0f, v);
        }
    }
}
