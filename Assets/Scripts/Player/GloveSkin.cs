using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// [김유나] 왕장갑·파워 장갑을 고르면 두 손 그림을 그 장갑으로 바꿔 끼움. 둘 다 있으면 가장 최근에 고른 장갑.
/// 손 스크립트·애니메이션은 그대로 두고, 애니메이터가 맨손 그림을 넣은 뒤(LateUpdate) 같은 자리의 장갑 그림으로 바꿈.
/// 장갑 그림은 맨손과 화면 높이가 같도록 PPU 를 맞춰 둠 (Resources/Gloves/*.png.meta).
/// </summary>
[DefaultExecutionOrder(-50)] // 손 잔상(DashTrail, 손 LateUpdate)이 바뀐 그림을 복사하도록 먼저
public class GloveSkin : MonoBehaviour
{
    static readonly string[] Slots = { "L_open", "L_clap", "R_open", "R_clap" };
    static readonly string[] BareNames = { "left_hand", "left_hand_clap", "right_hand", "right_hand_clap" };

    // 아무 손 그림(맨손·장갑) → 칸 번호
    readonly Dictionary<Sprite, int> slotOf = new Dictionary<Sprite, int>();
    readonly Dictionary<string, int> bareSlot = new Dictionary<string, int>();
    Sprite[] big, power;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Create()
    {
        var go = new GameObject("GloveSkin");
        go.hideFlags = HideFlags.HideInHierarchy;
        DontDestroyOnLoad(go);
        go.AddComponent<GloveSkin>();
    }

    void Awake()
    {
        big = Load("big");
        power = Load("pow");
        for (int i = 0; i < BareNames.Length; i++) bareSlot[BareNames[i]] = i;
    }

    Sprite[] Load(string kind)
    {
        var set = new Sprite[Slots.Length];
        for (int i = 0; i < Slots.Length; i++)
        {
            set[i] = Resources.Load<Sprite>($"Gloves/{kind}_{Slots[i]}");
            if (set[i]) slotOf[set[i]] = i;
        }
        return set;
    }

    /// 지금 끼고 있는 장갑 그림 세트 (맨손이면 null)
    Sprite[] Current()
    {
        var applied = PlayerStats.AppliedUpgrades;
        for (int i = applied.Count - 1; i >= 0; i--)
        {
            var u = applied[i];
            if (u == null || u.kind != UpgradeKind.Stat) continue;
            if (u.stat == StatType.ClapRange) return big;
            if (u.stat == StatType.ClapDamage) return power;
        }
        return null;
    }

    readonly Dictionary<Component, (SpriteRenderer r, Sprite[] bare)> hands = new Dictionary<Component, (SpriteRenderer, Sprite[])>();

    const float PickScale = 1.3f; // 강화 고르는 화면에선 손을 크게 (카드 위에 올리기 쉽게)
    float pick = 1f;

    void LateUpdate()
    {
        var set = Current();
        Apply(HandRegistry.Left as Component, set);
        Apply(HandRegistry.Right as Component, set);

        if (!GameManager.Paused)
        {
            bool selecting = GameManager.Instance && GameManager.Instance.State == GameState.ItemSelect;
            pick = Mathf.MoveTowards(pick, selecting ? PickScale : 1f, Time.unscaledDeltaTime * 3f);
        }
        Enlarge(HandRegistry.Left as Component);
        Enlarge(HandRegistry.Right as Component);
    }

    // 손 크기는 PlayerController.Update 가 새로 정함 (일시정지 중엔 안 정함) → 새로 정해졌을 때만 곱해서 겹쳐 커지지 않게
    readonly Dictionary<Transform, (Vector3 normal, Vector3 shown)> enlarged = new Dictionary<Transform, (Vector3, Vector3)>();
    void Enlarge(Component hand)
    {
        if (!hand) return;
        var t = hand.transform;
        var normal = enlarged.TryGetValue(t, out var e) && t.localScale == e.shown ? e.normal : t.localScale;
        t.localScale = normal * pick;
        enlarged[t] = (normal, t.localScale);
    }

    void Apply(Component hand, Sprite[] set)
    {
        if (!hand) return;
        if (!hands.TryGetValue(hand, out var h) || !h.r)
        {
            var anim = hand.GetComponentInChildren<Animator>();
            h = (anim ? anim.GetComponent<SpriteRenderer>() : null, new Sprite[Slots.Length]);
            hands[hand] = h;
        }
        var r = h.r;
        if (!r || !r.sprite) return;

        int slot;
        if (bareSlot.TryGetValue(r.sprite.name, out slot)) h.bare[slot] = r.sprite; // 맨손 그림 기억 (장갑을 벗을 때 되돌림)
        else if (!slotOf.TryGetValue(r.sprite, out slot)) return;                  // 손 그림이 아니면 건드리지 않음

        var want = set != null ? set[slot] : h.bare[slot];
        if (want && r.sprite != want) r.sprite = want;
    }
}
