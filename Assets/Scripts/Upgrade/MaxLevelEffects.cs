using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 능력치 강화 최대 단계 특수 효과. 기획(노션 12/19 수정본).
/// 박수 공격 N회마다 발동 (3차 피드백: 왕장갑·우정 팔찌는 5회, 나머지 3회):
///   왕장갑   [초특급레전드 왕손]       : 손 크기 일시 2배 + 반경 120px 거대 박수 (공격력 = 지금 박수 공격력)
///   에너지드링크 [카페인 99999%]      : 3초간 박수 쿨타임 0.15초 (PlayerStats.ClapCooldown 이 읽음)
///   우정 팔찌 [천하무적우정합체 초강력빔] : 두 손 중점에서 화면 끝까지 십자 레이저 (피해 1)
///   운동화   [슈퍼울트라와다다 질주]    : 3초간 질주 (이동 속도 2.2배, 말벌 스턴 무시)
/// 항상 발동 (2단계):
///   파워 장갑 [초필살 핵주먹]          : 처치 지점에서 0.1초 간격으로 최대 3번 연쇄 폭발 (반경 150px, 피해 2)
/// "박수 공격" = 타이밍·거리 조건을 통과한 박수 (몬스터 타격 여부 무관), 인게임에서만 셈.
/// 씬에 안 놓아도 자동 생성됨. 디버그: 인게임에서 M 키 → 능력치 아이템 전부 최대 단계.
/// </summary>
public class MaxLevelEffects : MonoBehaviour
{
    public const int Every = 3;                  // 카페인·질주
    public const int GiantEvery = 5;             // 왕장갑 (3차 피드백 3 → 5)
    public const int LaserEvery = 5;             // 우정 팔찌 십자 레이저 (3차 피드백 3 → 5)
    public const float GiantRadius = 1.2f;       // 120px (3차 피드백 1.8 → 1.2)
    public const int GiantDamage = 1;            // 3차 피드백 2 → 1 (파워 장갑이면 그 공격력)
    public const float GiantHandScale = 2f;
    public const float GiantReadyScale = 1.5f;   // [김유나] 거대 박수 직전(4번째 박수 뒤) 손 크기
    public const float GiantHandTime = 0.5f;     // "일시적으로" (기획 미정, 임시값)
    public const float CaffeineTime = 3f;
    public const float CaffeineCooldown = 0.15f;
    const float LaserTravelTime = 0.14f;
    const float LaserHoldTime = 0.5f;            // 빔이 화면에 남는 시간 (유나 요청으로 길게, 예전 0.08초)
    const float LaserFadeTime = 0.2f;
    public const float LaserLength = 4f;         // 카메라 없을 때만 쓰는 반쪽 길이 (평소엔 화면 끝까지)
    public const float LaserWidth = 0.6f;        // 두께 (기획 미정, 임시 60px)
    public const float DashTime = 3f;
    public const float DashSpeedMul = 2.2f;      // 3차 피드백 1.5 → 2.2
    public const float ExplosionRadius = 1.5f;   // 150px
    public const int ExplosionDamage = 2;
    const float ExplosionInterval = 0.1f;
    public const int MaxExplosions = 3;

    static MaxLevelEffects instance;

    public static int AttackCount { get; private set; }
    /// 손 크기 추가 배율 (PlayerController 가 곱함)
    public static float HandScaleMultiplier => instance != null ? instance.handScale : 1f;
    // [김유나] 다음 박수가 거대 박수면 미리 커져서 예고
    float TargetHandScale => giantTimer > 0f ? GiantHandScale : IsGiantTurn(AttackCount + 1) ? GiantReadyScale : 1f;
    const float HandScaleBlendTime = 0.15f;      // 크기 바뀔 때 튀지 않게
    float handScale = 1f;
    /// 이동 속도 추가 배율 (PlayerController 가 곱함)
    public static float SpeedMultiplier => IsDashing ? DashSpeedMul : 1f;
    /// 질주 중이면 말벌 스턴 무시
    public static bool IsDashing => instance != null && instance.dashTimer > 0f;
    /// 카페인 99999% 발동 중 (박수 쿨타임 0.15초)
    public static bool CaffeineActive => instance != null && instance.caffeineTimer > 0f;

    public static bool BigGloveMaxed => PlayerStats.IsMaxed(StatType.ClapRange);
    public static bool EnergyDrinkMaxed => PlayerStats.IsMaxed(StatType.ClapCooldown);
    public static bool CoupleRingMaxed => PlayerStats.IsMaxed(StatType.TimingWindow);
    public static bool SneakersMaxed => PlayerStats.IsMaxed(StatType.HandSpeed);
    public static bool PowerGloveMaxed => PlayerStats.IsMaxed(StatType.ClapDamage);

    float giantTimer, dashTimer, caffeineTimer;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoCreate()
    {
        if (instance != null) return;
        var go = new GameObject("MaxLevelEffects");
        DontDestroyOnLoad(go);
        go.AddComponent<MaxLevelEffects>();
    }

    void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
    }

    int waveVersion;
    void OnEnable()
    {
        GameEvents.StateChanged += OnStateChanged;
        GameEvents.WaveStarted += InvalidateChains;
    }

    void OnDisable()
    {
        GameEvents.StateChanged -= OnStateChanged;
        GameEvents.WaveStarted -= InvalidateChains;
        waveVersion++;
    }

    void InvalidateChains(int _) => waveVersion++;

    void OnStateChanged(GameState prev, GameState next)
    {
        waveVersion++;
        // 새 게임 시작(메인/결과 → 인게임) 시 초기화
        if (next == GameState.InGame && prev != GameState.ItemSelect) ResetAll();
    }

    public static void ResetAll()
    {
        AttackCount = 0;
        if (instance == null) return;
        instance.giantTimer = 0f;
        instance.handScale = 1f;
        instance.dashTimer = 0f;
        instance.caffeineTimer = 0f;
    }

    /// ClapUtility.Clap 이 성공한 박수마다 호출. 이번 박수가 몇 번째인지 반환 (인게임 아닐 때 0 = 발동 없음)
    public static int RegisterAttack()
    {
        var gm = GameManager.Instance;
        if (gm != null && gm.State != GameState.InGame) return 0;
        AttackCount++;
        return AttackCount;
    }

    static bool IsTurn(int count, int every) => count > 0 && count % every == 0;

    /// 이번 박수가 왕장갑 거대 박수인지 (ClapUtility 가 반경·피해에 사용)
    public static bool IsGiantTurn(int count) => BigGloveMaxed && IsTurn(count, GiantEvery);

    /// 기본 판정 직후 호출 (왕장갑 거대 박수 판정은 ClapUtility 에서 처리). 레이저로 맞힌 수 반환
    public static int TriggerAfterClap(Vector2 pos, int count)
    {
        if (instance == null || count <= 0) return 0;
        int hits = 0;
        if (IsGiantTurn(count))
        {
            instance.giantTimer = GiantHandTime;
            Flash.Circle(pos, GiantRadius, new Color(1f, 0.85f, 0.2f), 0.3f);
            SfxManager.Play("giant_clap");
            Debug.Log("[최대 강화] 초특급레전드 왕손: 거대 박수");
        }
        if (EnergyDrinkMaxed && IsTurn(count, Every))
        {
            instance.caffeineTimer = CaffeineTime;
            SfxManager.Play("caffeine");
            Debug.Log("[최대 강화] 카페인 99999%: 3초간 박수 쿨타임 0.15초");
        }
        if (CoupleRingMaxed && IsTurn(count, LaserEvery))
        {
            hits += CrossLaser(pos);
            SfxManager.Play("laser");
            Debug.Log($"[최대 강화] 천하무적우정합체 초강력빔: 맞힌 수 {hits}");
        }
        if (SneakersMaxed && IsTurn(count, Every))
        {
            instance.dashTimer = DashTime;
            SfxManager.Play("dash");
            Debug.Log("[최대 강화] 슈퍼울트라와다다 질주: 3초");
        }
        return hits;
    }

    public static int Explode(Vector2 center)
    {
        if (ItemInventory.Instance) ItemInventory.Instance.PlayPowerGloveExplosion(center, ExplosionRadius);
        SfxManager.Play("explosion", 0.8f, 0f);
        return ClapUtility.DamageInRadius(center, ExplosionRadius, ExplosionDamage, DamageSource.Clap);
    }

    public static void ContinueExplosions(List<Vector2> kills)
    {
        var game = GameManager.Instance;
        if (!instance || !game || kills.Count < 2 || game.State != GameState.InGame) return;
        // 다른 박수가 먼저 들어와도 원래 박수의 처치 목록과 배율을 유지한다.
        instance.StartCoroutine(instance.Chain(new List<Vector2>(kills), game, game.ComboMultiplier));
    }

    IEnumerator Chain(List<Vector2> kills, GameManager game, float multiplier)
    {
        int version = waveVersion;
        for (int i = 1; i < kills.Count && i < MaxExplosions; i++)
        {
            yield return new WaitForSeconds(ExplosionInterval);
            if (version != waveVersion || !game || game.IsTimeUp || game.State != GameState.InGame) yield break;
            int previousKills = kills.Count;
            ClapUtility.ResolveExplosion(kills[i], kills);
            game.AwardChainKills(previousKills, kills.Count - previousKills, multiplier);
        }
    }

    static int CrossLaser(Vector2 pos)
    {
        var cam = Camera.main;
        Rect bounds;
        if (cam)
        {
            float depth = -cam.transform.position.z;
            Vector2 min = cam.ViewportToWorldPoint(new Vector3(0, 0, depth));
            Vector2 max = cam.ViewportToWorldPoint(new Vector3(1, 1, depth));
            bounds = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
        else if (WaveManager.Instance) bounds = WaveManager.Instance.PlayRect;
        else return 0;

        // 박수 점수와 연쇄 폭발이 확정되기 전에 양 축의 피해를 한 번만 처리한다.
        var targets = new HashSet<IDamageable>();
        var colliders = new List<Collider2D>();
        void Fire(Vector2 a, Vector2 b)
        {
            Vector2 size = Vector2.Max(b - a, Vector2.one * LaserWidth);
            var filter = new ContactFilter2D { useTriggers = Physics2D.queriesHitTriggers };
            filter.SetLayerMask(Physics2D.DefaultRaycastLayers);
            Physics2D.OverlapBox((a + b) * .5f, size, 0f, filter, colliders);
            foreach (var collider in colliders)
            {
                var target = collider.GetComponentInParent<IDamageable>();
                if (target == null || target is MonsterBase mb && mb.IsDead) continue;
                if (targets.Add(target)) target.TakeDamage(1, DamageSource.Clap);
            }
            instance.StartCoroutine(Flash.Beam(pos, a, b));
        }
        Fire(new Vector2(bounds.xMin, pos.y), new Vector2(bounds.xMax, pos.y));
        Fire(new Vector2(pos.x, bounds.yMin), new Vector2(pos.x, bounds.yMax));
        return targets.Count;
    }

    void Update()
    {
        if (GameManager.Paused) return;
        if (giantTimer > 0f) giantTimer -= Time.deltaTime;
        if (dashTimer > 0f) dashTimer -= Time.deltaTime;
        if (caffeineTimer > 0f) caffeineTimer -= Time.deltaTime;
        handScale = Mathf.MoveTowards(handScale, TargetHandScale, (GiantHandScale - 1f) / HandScaleBlendTime * Time.deltaTime);

        if (DebugFlags.Enabled && Input.GetKeyDown(KeyCode.M) && UpgradeManager.Instance != null
            && GameManager.Instance != null && GameManager.Instance.State == GameState.InGame)
        {
            UpgradeManager.Instance.DebugMaxAllStats();
            Debug.Log("[디버그] 능력치 강화 전부 최대 단계");
        }
    }

    /// 임시 이펙트 (진짜 이펙트 생기면 교체)
    static class Flash
    {
        static Material mat;
        static Material Mat => mat != null ? mat : (mat = new Material(Shader.Find("Sprites/Default")));

        static LineRenderer Make(Color c, float width, float life)
        {
            var go = new GameObject("MaxFx");
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = Mat;
            lr.startColor = lr.endColor = c;
            lr.startWidth = lr.endWidth = width;
            lr.sortingOrder = 50;
            lr.useWorldSpace = true;
            if (life > 0f) Object.Destroy(go, life);
            return lr;
        }

        public static void Circle(Vector2 center, float r, Color c, float life)
        {
            var lr = Make(c, 0.08f, life);
            const int seg = 48;
            lr.loop = true;
            lr.positionCount = seg;
            for (int i = 0; i < seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                lr.SetPosition(i, center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r);
            }
        }

        public static IEnumerator Beam(Vector2 origin, Vector2 a, Vector2 b)
        {
            var glow = Make(new Color(1f, .1f, .45f, .32f), LaserWidth * 1.6f, 0f);
            var body = Make(new Color(1f, .25f, .58f), LaserWidth, 0f);
            var core = Make(Color.white, LaserWidth * .38f, 0f);
            var layers = new[] { glow, body, core };
            body.transform.SetParent(glow.transform);
            core.transform.SetParent(glow.transform);
            body.sortingOrder = glow.sortingOrder + 1;
            core.sortingOrder = glow.sortingOrder + 2;
            const float fadeStart = LaserTravelTime + LaserHoldTime;
            const float lifetime = fadeStart + LaserFadeTime;
            for (float elapsed = 0f; elapsed < lifetime && glow; elapsed += Time.deltaTime)
            {
                float reach = Mathf.Clamp01(elapsed / LaserTravelTime);
                float opacity = 1f - Mathf.InverseLerp(fadeStart, lifetime, elapsed);
                foreach (var line in layers)
                {
                    line.SetPosition(0, Vector2.Lerp(origin, a, reach));
                    line.SetPosition(1, Vector2.Lerp(origin, b, reach));
                    line.widthMultiplier = opacity;
                    Color color = line.startColor;
                    color.a = line == glow ? .32f * opacity : opacity;
                    line.startColor = line.endColor = color;
                }
                yield return null;
            }
            if (glow) Object.Destroy(glow.gameObject);
        }
    }
}
