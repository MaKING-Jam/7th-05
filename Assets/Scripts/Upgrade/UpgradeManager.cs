using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 웨이브 클리어 후 강화 아이템 3개 제시 → 박수(또는 1/2/3 키, UI 버튼)로 선택
/// → 능력치형은 PlayerStats, 사용형은 ItemInventory 에 적용. 선택 시간 제한 없음.
/// - 월드 카드 방식: cards 배열에 UpgradeCard 3개 연결. 손을 카드 위에 두고 박수 치면 선택.
/// - UI 방식(조혜민): GameEvents.UpgradesOffered 구독해서 화면 그리고, 버튼에서 UpgradeManager.Instance.Choose(i) 호출.
/// </summary>
public class UpgradeManager : MonoBehaviour
{
    public static UpgradeManager Instance { get; private set; }

    [SerializeField] PlayerStats playerStats;
    [SerializeField] ItemInventory itemInventory;
    [Tooltip("등장 가능한 강화 아이템 전체")]
    [SerializeField] List<UpgradeData> pool = new List<UpgradeData>();
    [SerializeField, Min(1)] int offerCount = 3;

    [Header("월드 카드 (선택 사항)")]
    [SerializeField] UpgradeCard[] cards;
    [Tooltip("박수 위치(두 손 중점)에서 카드를 찾는 반경")]
    [SerializeField] float cardPickRadius = 0.3f;

    [Header("디버그")]
    [Tooltip("아이템 선택 화면에서 1/2/3 키로도 선택 (테스트용)")]
    [SerializeField] bool numberKeysPick = true;

    readonly List<UpgradeData> offers = new List<UpgradeData>();
    readonly Dictionary<UpgradeData, int> stacks = new Dictionary<UpgradeData, int>();
    static readonly Collider2D[] buffer = new Collider2D[16];

    public IReadOnlyList<UpgradeData> CurrentOffers => offers;
    public bool IsOffering => offers.Count > 0;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
        if (playerStats == null) playerStats = FindObjectOfType<PlayerStats>();
        if (itemInventory == null) itemInventory = FindObjectOfType<ItemInventory>();
        HideCards();
    }

    void OnEnable() => GameEvents.Clapped += HandleClapped;
    void OnDisable() => GameEvents.Clapped -= HandleClapped;

    public void ResetRun()
    {
        stacks.Clear();
        offers.Clear();
        HideCards();
    }

    public int GetStacks(UpgradeData u) => u != null && stacks.TryGetValue(u, out var n) ? n : 0;

    /// 아이템 제시. 줄 수 있는 아이템이 하나도 없으면 false
    public bool OfferUpgrades()
    {
        offers.Clear();
        var candidates = new List<UpgradeData>();
        foreach (var u in pool)
            if (u != null && u.weight > 0f && GetStacks(u) < u.maxStacks && !candidates.Contains(u))
                candidates.Add(u);

        // 가중치 랜덤, 중복 없이
        while (offers.Count < offerCount && candidates.Count > 0)
        {
            float total = 0f;
            foreach (var c in candidates) total += c.weight;
            float r = Random.value * total;
            int pick = candidates.Count - 1;
            for (int i = 0; i < candidates.Count; i++)
            {
                r -= candidates[i].weight;
                if (r <= 0f) { pick = i; break; }
            }
            offers.Add(candidates[pick]);
            candidates.RemoveAt(pick);
        }

        if (offers.Count == 0) return false;

        ShowCards();
        GameEvents.RaiseUpgradesOffered(offers);
        return true;
    }

    /// index 번째 제시 아이템 선택 (UI 버튼에서 호출 가능)
    public void Choose(int index)
    {
        if (index < 0 || index >= offers.Count) return;
        var chosen = offers[index];
        stacks[chosen] = GetStacks(chosen) + 1;
        if (chosen.kind == UpgradeKind.Stat)
        {
            if (playerStats != null) playerStats.AddUpgrade(chosen);
            else Debug.LogWarning("[UpgradeManager] PlayerStats 가 씬에 없어 효과가 적용되지 않음");
        }
        else
        {
            if (itemInventory != null) itemInventory.Add(chosen.consumable, chosen.charges);
            else Debug.LogWarning("[UpgradeManager] ItemInventory 가 씬에 없어 아이템이 지급되지 않음");
        }

        offers.Clear();
        HideCards();
        GameEvents.RaiseUpgradeChosen(chosen);
    }

    void Update()
    {
        if (!numberKeysPick || !IsOffering) return;
        for (int i = 0; i < offers.Count && i < 9; i++)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1 + i) || Input.GetKeyDown(KeyCode.Keypad1 + i))
            {
                Choose(i);
                return;
            }
        }
    }

    void HandleClapped(Vector2 pos, bool success)
    {
        if (!success || !IsOffering || cards == null) return;

        int n = Physics2D.OverlapCircleNonAlloc(pos, cardPickRadius, buffer);
        UpgradeCard best = null;
        float bestDist = float.MaxValue;
        for (int i = 0; i < n; i++)
        {
            var card = buffer[i].GetComponentInParent<UpgradeCard>();
            if (card == null || !card.gameObject.activeInHierarchy) continue;
            float d = Vector2.Distance(pos, card.transform.position);
            if (d < bestDist) { bestDist = d; best = card; }
        }
        if (best != null) Choose(best.Index);
    }

    void ShowCards()
    {
        if (cards == null) return;
        for (int i = 0; i < cards.Length; i++)
        {
            if (cards[i] == null) continue;
            bool has = i < offers.Count;
            cards[i].gameObject.SetActive(has);
            if (has) cards[i].Setup(i, offers[i], GetStacks(offers[i]));
        }
    }

    void HideCards()
    {
        if (cards == null) return;
        foreach (var c in cards) if (c != null) c.gameObject.SetActive(false);
    }
}
