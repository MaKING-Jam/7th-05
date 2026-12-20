using UnityEngine;

public enum UpgradeKind
{
    Stat,        // 능력치 강화형 (즉시 적용, 게임 끝까지 유지)
    Consumable,  // 오브젝트 생성형 (다음 웨이브 첫 박수 때 자동 생성. 사용 키/강화 단계 없음)
}

public enum ConsumableType
{
    Trap,    // 트랩: 반경 300px 안 몬스터를 150px/s 로 중심에 끌어당김, 5초
    Web,     // 거미줄: 반경 300px 안 몬스터 이동 정지, 5초
    Bomb,    // 폭탄: 2초 뒤 반경 350px 안 몬스터 2 피해
}

/// <summary>
/// 강화 아이템 하나. Create → Sesco → Upgrade Data
/// 예) 에너지 드링크: kind=Stat, stat=ClapCooldown, modifier=Add, value=-0.15, maxStacks=3
///     왕장갑:       stat=ClapRange +0.15, extraEffects = MaxHandDistance +0.4, HandScale +0.3
///     트랩:         kind=Consumable, consumable=Trap (다음 웨이브 첫 박수 때 생성)
/// </summary>
[CreateAssetMenu(menuName = "Sesco/Upgrade Data", fileName = "Upgrade_")]
public class UpgradeData : ScriptableObject
{
    public string displayName = "새 강화";
    [TextArea(2, 4)] public string description;
    [Tooltip("선택 카드에 표시할 한 줄 요약")]
    public string cardSummary;
    public Sprite icon;

    public UpgradeKind kind = UpgradeKind.Stat;

    [Header("능력치 강화형")]
    public StatType stat;
    public ModifierType modifier = ModifierType.Add;
    public float value = 0.1f;
    [Tooltip("추가 능력치 효과 (왕장갑: 반경 + 거리 + 손 크기)")]
    public StatEffect[] extraEffects;

    [Header("최대 강화 획득 팝업")]
    public Sprite maxEffectTitleImage;
    [Tooltip("제목 이미지가 없을 때 사용할 이름")]
    public string maxEffectTitle;
    [TextArea(2, 4)] public string maxEffectDescription;
    public AudioClip maxEffectSound;

    [Header("오브젝트 생성형")]
    public ConsumableType consumable;
    [Tooltip("한 번 고를 때 생성되는 개수")]
    [Min(1)] public int charges = 1;

    [Header("등장")]
    [Tooltip("한 판에서 최대 몇 번까지 고를 수 있는지 (능력치형 = 최대 강화 단계. 오브젝트형은 제한 없음 → 크게)")]
    [Min(1)] public int maxStacks = 3;
    [Tooltip("등장 가중치 (높을수록 자주 나옴)")]
    [Min(0)] public float weight = 1f;

    /// 주 효과 + 추가 효과 전부
    public System.Collections.Generic.IEnumerable<StatEffect> Effects
    {
        get
        {
            yield return new StatEffect(stat, value, modifier);
            if (extraEffects == null) yield break;
            foreach (var e in extraEffects) yield return e;
        }
    }
}
