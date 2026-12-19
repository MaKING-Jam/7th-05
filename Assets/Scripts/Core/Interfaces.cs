using UnityEngine;

// 단위 메모: 100 PPU 기준 → 기획서 px ÷ 100 = 유닛 (500px/s = 5, 반경 70px = 0.7)

public enum DamageSource
{
    Clap,  // 박수
    Bomb,  // 폭탄 아이템 (콤보/동시처치 점수 미적용)
}

/// <summary>
/// 피해를 받을 수 있는 대상 (몬스터). Collider2D 가 있어야 판정에 걸림.
/// MonsterBase 를 상속하면 자동으로 구현됨.
/// </summary>
public interface IDamageable
{
    void TakeDamage(int amount, DamageSource source);
}

/// <summary>
/// 손 (김지선). 손 스크립트에서 구현하고 OnEnable 에서 HandRegistry.Register(this) 호출.
/// 말벌 돌진(조혜민)은 HandRegistry.Nearest() 로 대상을 찾고 Stun() 호출.
/// </summary>
public interface IHand
{
    bool IsLeft { get; }
    Vector2 Position { get; }
    void Stun(float seconds);
}

public static class HandRegistry
{
    public static IHand Left { get; private set; }
    public static IHand Right { get; private set; }

    public static void Register(IHand hand)
    {
        if (hand.IsLeft) Left = hand; else Right = hand;
    }

    public static void Unregister(IHand hand)
    {
        if (Left == hand) Left = null;
        if (Right == hand) Right = null;
    }

    public static bool HasBothHands => Left != null && Right != null;

    /// 두 손의 중점 (손이 없으면 fallback)
    public static Vector2 Midpoint(Vector2 fallback)
    {
        if (HasBothHands) return (Left.Position + Right.Position) * 0.5f;
        if (Left != null) return Left.Position;
        if (Right != null) return Right.Position;
        return fallback;
    }

    public static IHand Nearest(Vector2 from)
    {
        if (Left == null) return Right;
        if (Right == null) return Left;
        return (Left.Position - from).sqrMagnitude <= (Right.Position - from).sqrMagnitude ? Left : Right;
    }
}

/// <summary>
/// 박수 쿨타임 (기획: 시도 후 1초, 쿨타임 중 한 명이라도 누르면 쿨타임 초기화).
/// 손 입력 쪽에서: 키 누를 때마다 OnClapKeyPressed() → false 면 무시.
/// 박수 판정을 시도했으면 StartCooldown().
/// UI 게이지: ClapCooldown.Normalized (0 = 준비 완료, 1 = 막 시작)
/// </summary>
public static class ClapCooldown
{
    static float readyTime;

    public static bool IsReady => Time.time >= readyTime;
    public static float Remaining => Mathf.Max(0f, readyTime - Time.time);
    public static float Normalized => PlayerStats.ClapCooldown <= 0f ? 0f : Mathf.Clamp01(Remaining / PlayerStats.ClapCooldown);

    /// 키 입력 시 호출. 쿨타임 중이면 쿨타임을 처음부터 다시 시작하고 false 반환
    public static bool OnClapKeyPressed()
    {
        if (IsReady) return true;
        StartCooldown();
        return false;
    }

    public static void StartCooldown() => readyTime = Time.time + PlayerStats.ClapCooldown;
    public static void ResetCooldown() => readyTime = 0f;
}

/// <summary>
/// 박수 판정 공용 함수 (김지선 파트에서 사용).
///   1) 두 손 모두 키 입력 → ClapUtility.CanClap(왼손위치, 오른손위치, 왼손입력시각, 오른손입력시각)
///   2) ClapUtility.Clap(두 손 중점, 성공여부)  → 범위 내 몬스터 피해 1 + GameEvents.Clapped
///   3) ClapCooldown.StartCooldown()
/// </summary>
public static class ClapUtility
{
    static readonly Collider2D[] buffer = new Collider2D[64];

    /// 마지막 Clap() 이 몬스터를 1마리 이상 맞혔는지 (GameEvents.Clapped 구독자가 읽음)
    public static bool LastClapHit { get; private set; }

    /// 박수 한 번의 피해(기본 + 최대 강화 효과 + 핵주먹 폭발)를 처리하는 중이면 true.
    /// GameManager 는 이 동안의 처치 점수를 모았다가 ClapResolved 때 콤보 배율로 지급함
    public static bool IsResolving { get; private set; }
    static readonly System.Collections.Generic.List<Vector2> killPositions = new System.Collections.Generic.List<Vector2>();
    static int resolvingKills;

    static void OnKilledWhileResolving(GameObject monster, int score)
    {
        resolvingKills++;
        if (monster != null) killPositions.Add(monster.transform.position);
    }

    /// 두 손 거리 ≤ 최대 거리 && 입력 시간차 ≤ 허용 시간
    public static bool CanClap(Vector2 left, Vector2 right, float leftPressTime, float rightPressTime)
    {
        return Vector2.Distance(left, right) <= PlayerStats.MaxHandDistance
            && Mathf.Abs(leftPressTime - rightPressTime) <= PlayerStats.TimingWindow;
    }

    /// 박수 실행. success=true 면 반경 내 모든 몬스터에 PlayerStats.ClapDamage 피해. 맞힌 수 반환.
    /// success=false (거리/타이밍 초과, 한 명만 입력, 쿨타임 중 입력) 는 피해 없이 실패 이벤트만 → 콤보 초기화
    public static int Clap(Vector2 position, bool success = true)
    {
        int hits = 0;
        if (success)
        {
            IsResolving = true;
            resolvingKills = 0;
            killPositions.Clear();
            GameEvents.MonsterKilled += OnKilledWhileResolving;
            try
            {
                // 최대 강화 특수 효과: 박수 공격 N회마다 (MaxLevelEffects)
                int attackCount = MaxLevelEffects.RegisterAttack();
                bool giant = MaxLevelEffects.IsGiantTurn(attackCount);
                int damage = PlayerStats.ClapDamage;
                hits = DamageInRadius(position,
                    giant ? MaxLevelEffects.GiantRadius : PlayerStats.ClapRange,
                    giant ? Mathf.Max(MaxLevelEffects.GiantDamage, damage) : damage, DamageSource.Clap);
                hits += MaxLevelEffects.TriggerAfterClap(position, attackCount);
                // 파워 장갑 최대: 이번 박수로 처치된 몬스터가 폭발 (폭발 처치도 연쇄, 박수당 최대 3번)
                if (MaxLevelEffects.PowerGloveMaxed) hits += MaxLevelEffects.ChainExplosions(killPositions);
            }
            finally
            {
                GameEvents.MonsterKilled -= OnKilledWhileResolving;
                IsResolving = false;
            }
        }
        LastClapHit = hits > 0;
        // Clapped 보다 먼저: 메인/아이템 선택 화면 박수로 상태가 바뀌기 전에 콤보 처리
        GameEvents.RaiseClapResolved(hits, success ? resolvingKills : 0);
        GameEvents.RaiseClapped(position, success);
        return hits;
    }

    public static int DamageInRadius(Vector2 position, float radius, int amount, DamageSource source)
    {
        int hits = 0;
        int n = Physics2D.OverlapCircleNonAlloc(position, radius, buffer);
        // 같은 몬스터에 콜라이더가 여러 개여도 한 번만
        var done = new System.Collections.Generic.HashSet<IDamageable>();
        for (int i = 0; i < n; i++)
        {
            var target = buffer[i].GetComponentInParent<IDamageable>();
            if (target == null || !done.Add(target)) continue;
            if (target is MonsterBase mb && mb.IsDead) continue; // 이번 프레임에 죽어 Destroy 대기 중
            target.TakeDamage(amount, source);
            hits++;
        }
        return hits;
    }
}
