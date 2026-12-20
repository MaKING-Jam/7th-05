using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 웨이브 클리어 후 강화 아이템 3개 제시 → 박수(또는 1/2/3 키, UI 버튼)로 선택
/// → 능력치형은 PlayerStats, 오브젝트 생성형은 ItemInventory 에 적용. 30초 안에 안 고르면 무작위로 고름.
/// 기획 규칙: 직전에 고른 아이템은 다음 선택지에 꼭 나옴(최대 단계면 제외), 나머지는 무작위,
///           최대 단계 아이템은 제외, 한 선택지 안에 중복 없음.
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
    [Tooltip("이 시간 안에 안 고르면 무작위로 하나 고름 (초, 0 = 제한 없음)")]
    [SerializeField, Min(0f)] float selectTimeLimit = 30f;

    [Header("월드 카드 (선택 사항)")]
    [SerializeField] UpgradeCard[] cards;
    [Tooltip("박수 위치(두 손 중점)에서 카드를 찾는 반경")]
    [SerializeField] float cardPickRadius = 0.3f;

    [Header("디버그")]
    [Tooltip("아이템 선택 화면에서 1/2/3 키로도 선택 (테스트용)")]
    [SerializeField] bool numberKeysPick = true;

    readonly List<UpgradeData> offers = new List<UpgradeData>();
    readonly Dictionary<UpgradeData, int> stacks = new Dictionary<UpgradeData, int>();
    UpgradeData lastChosen;
    UpgradeCard pickedCard;   // [김유나] 고른 뒤 다음 웨이브 전까지 남겨 두는 카드
    Vector3 pickedBaseScale;
    const float PickedScale = 1.12f;
    static readonly Collider2D[] buffer = new Collider2D[16];

    public IReadOnlyList<UpgradeData> CurrentOffers => offers;
    public bool IsOffering => offers.Count > 0;
    /// 고르기 남은 시간 (초). 제한 없거나 고르는 중이 아니면 0
    public float SelectTimeLeft { get; private set; }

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
        lastChosen = null;
        HideCards();
    }

    /// 선택 없이 제시 취소 (디버그 건너뛰기용)
    public void CancelOffer()
    {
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

        // 직전에 고른 아이템은 확정 (최대 단계면 candidates 에 없음)
        if (lastChosen != null && candidates.Remove(lastChosen)) offers.Add(lastChosen);

        // 나머지는 가중치 랜덤, 중복 없이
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
        Shuffle(offers); // 확정 아이템이 항상 첫 칸에 오지 않게

        SelectTimeLeft = selectTimeLimit;
        ShowCards();
        GameEvents.RaiseUpgradesOffered(offers);
        return true;
    }

    /// 디버그: 능력치 강화형 아이템을 전부 최대 단계로 (MaxLevelEffects 의 M 키)
    public void DebugMaxAllStats()
    {
        foreach (var u in pool)
        {
            if (u == null || u.kind != UpgradeKind.Stat) continue;
            while (GetStacks(u) < u.maxStacks)
            {
                stacks[u] = GetStacks(u) + 1;
                if (playerStats != null) playerStats.AddUpgrade(u);
            }
        }
    }

    /// index 번째 제시 아이템 선택 (UI 버튼에서 호출 가능)
    public void Choose(int index)
    {
        if (index < 0 || index >= offers.Count) return;
        var chosen = offers[index];
        stacks[chosen] = GetStacks(chosen) + 1;
        lastChosen = chosen;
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
        SelectTimeLeft = 0f;
        ShowOnlyPicked(index); // 다음 웨이브까지 고른 카드만 남김 (GameManager 가 잠깐 기다렸다 넘어감)
        GameEvents.RaiseUpgradeChosen(chosen);
    }

    void Update()
    {
        if (pickedCard) // 고른 카드 살짝 커지기
            pickedCard.transform.localScale = Vector3.MoveTowards(pickedCard.transform.localScale,
                pickedBaseScale * PickedScale, pickedBaseScale.magnitude * Time.unscaledDeltaTime * 1.2f);
        if (!IsOffering || GameManager.Paused) return; // [김유나] 일시정지 중엔 선택 시간·숫자키 멈춤 (시간이 unscaled 라서)
        if (SelectTimeLeft > 0f)
        {
            int before = Mathf.CeilToInt(SelectTimeLeft);
            SelectTimeLeft -= Time.unscaledDeltaTime;
            int now = Mathf.CeilToInt(SelectTimeLeft);
            if (now != before && now >= 1 && now <= 5) SfxManager.Play("timer_tick");
            if (SelectTimeLeft <= 0f) { Choose(Random.Range(0, offers.Count)); return; } // 시간 초과: 무작위로 고름
        }
        if (!numberKeysPick) return;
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

    static void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    void ShowOnlyPicked(int index)
    {
        HideCards();
        if (cards == null || index >= cards.Length || cards[index] == null) return;
        pickedCard = cards[index];
        pickedBaseScale = pickedCard.transform.localScale;
        pickedCard.gameObject.SetActive(true);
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
        if (pickedCard) pickedCard.transform.localScale = pickedBaseScale;
        pickedCard = null;
        if (cards == null) return;
        foreach (var c in cards) if (c != null) c.gameObject.SetActive(false);
    }
}
