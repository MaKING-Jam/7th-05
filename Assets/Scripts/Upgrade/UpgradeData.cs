using UnityEngine;

public enum UpgradeKind
{
    Stat,        // 능력치 강화형 (즉시 적용, 게임 끝까지 유지)
    Consumable,  // 오브젝트 생성형 (사용 횟수 획득, 1/2/3 키로 사용)
}

public enum ConsumableType
{
    Trap,    // 트랩: 반경 3 안 몬스터를 1.5/s 로 중심에 끌어당김, 5초
    Web,     // 거미줄: 반경 1.5 안 몬스터 이동 정지, 5초
    Bomb,    // 폭탄: 2초 뒤 반경 2 안 몬스터 1 피해
}

/// <summary>
/// 강화 아이템 하나. Create → Sesco → Upgrade Data
/// 예) 에너지 드링크: kind=Stat, stat=ClapCooldown, modifier=Add, value=-0.15, maxStacks=3
///     트랩:         kind=Consumable, consumable=Trap, charges=1
/// </summary>
[CreateAssetMenu(menuName = "Sesco/Upgrade Data", fileName = "Upgrade_")]
public class UpgradeData : ScriptableObject
{
    public string displayName = "새 강화";
    [TextArea(2, 4)] public string description;
    public Sprite icon;

    public UpgradeKind kind = UpgradeKind.Stat;

    [Header("능력치 강화형")]
    public StatType stat;
    public ModifierType modifier = ModifierType.Add;
    public float value = 0.1f;

    [Header("오브젝트 생성형")]
    public ConsumableType consumable;
    [Tooltip("한 번 고를 때 얻는 사용 횟수")]
    [Min(1)] public int charges = 1;

    [Header("등장")]
    [Tooltip("한 판에서 최대 몇 번까지 고를 수 있는지")]
    [Min(1)] public int maxStacks = 3;
    [Tooltip("등장 가중치 (높을수록 자주 나옴)")]
    [Min(0)] public float weight = 1f;
}
