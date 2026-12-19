using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 능력치 강화 최대 단계(3단계) 특수 효과. 기획(노션 12/19): 박수 공격 3회마다 발동.
///   왕장갑   [초특급레전드 왕손]       : 손 크기 일시 2배 + 반경 180px 거대 박수 (공격력 2)
///   에너지드링크 [카페인 99999%]      : 두 손 잔상이 남고 0.3초 뒤 같은 위치에 추가 공격 (공격력 1)
///   커플링   [천하무적우정합체 초강력빔] : 두 손 중점 기준 십자 레이저 (방향당 400px, 피해 1)
///   운동화   [슈퍼울트라와다다 질주]    : 3초간 질주 (이동 속도 +50%, 말벌 스턴 무시)
/// "박수 공격" = 타이밍·거리 조건을 통과한 박수 (몬스터 타격 여부 무관), 인게임에서만 셈.
/// 씬에 안 놓아도 자동 생성됨. 디버그: 인게임에서 M 키 → 능력치 아이템 전부 최대 단계.
/// </summary>
public class MaxLevelEffects : MonoBehaviour
{
    public const int Every = 3;
    public const float GiantRadius = 1.8f;       // 180px
    public const int GiantDamage = 2;
    public const float GiantHandScale = 2f;
    public const float GiantHandTime = 0.5f;     // "일시적으로" (기획 미정, 임시값)
    public const float EchoDelay = 0.3f;
    public const float LaserLength = 4f;         // 방향당 400px
    public const float LaserWidth = 0.6f;        // 두께 (기획 미정, 임시 60px)
    public const float DashTime = 3f;
    public const float DashSpeedMul = 1.5f;

    static MaxLevelEffects instance;

    public static int AttackCount { get; private set; }
    /// 손 크기 추가 배율 (PlayerController 가 곱함)
    public static float HandScaleMultiplier => instance != null && instance.giantTimer > 0f ? GiantHandScale : 1f;
    /// 이동 속도 추가 배율 (PlayerController 가 곱함)
    public static float SpeedMultiplier => IsDashing ? DashSpeedMul : 1f;
    /// 질주 중이면 말벌 스턴 무시
    public static bool IsDashing => instance != null && instance.dashTimer > 0f;

    public static bool BigGloveMaxed => PlayerStats.IsMaxed(StatType.ClapRange);
    public static bool EnergyDrinkMaxed => PlayerStats.IsMaxed(StatType.ClapCooldown);
    public static bool CoupleRingMaxed => PlayerStats.IsMaxed(StatType.TimingWindow);
    public static bool SneakersMaxed => PlayerStats.IsMaxed(StatType.HandSpeed);

    float giantTimer, dashTimer;
    readonly List<(float time, Vector2 pos)> echoes = new List<(float, Vector2)>();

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

    void OnEnable() => GameEvents.StateChanged += OnStateChanged;
    void OnDisable() => GameEvents.StateChanged -= OnStateChanged;

    void OnStateChanged(GameState prev, GameState next)
    {
        // 새 게임 시작(메인/결과 → 인게임) 시 초기화
        if (next == GameState.InGame && prev != GameState.ItemSelect) ResetAll();
    }

    public static void ResetAll()
    {
        AttackCount = 0;
        if (instance == null) return;
        instance.giantTimer = 0f;
        instance.dashTimer = 0f;
        instance.echoes.Clear();
    }

    /// ClapUtility.Clap 이 성공한 박수마다 호출. 이번이 3회째(특수 효과 발동)면 true
    public static bool RegisterAttack()
    {
        var gm = GameManager.Instance;
        if (gm != null && gm.State != GameState.InGame) return false;
        AttackCount++;
        return AttackCount % Every == 0;
    }

    /// 3회째 박수의 기본 판정 직후 호출 (왕장갑 거대 박수는 ClapUtility 에서 처리)
    public static void TriggerAfterClap(Vector2 pos)
    {
        if (instance == null) return;
        if (BigGloveMaxed)
        {
            instance.giantTimer = GiantHandTime;
            Flash.Circle(pos, GiantRadius, new Color(1f, 0.85f, 0.2f), 0.3f);
            Debug.Log("[최대 강화] 초특급레전드 왕손: 거대 박수");
        }
        if (EnergyDrinkMaxed)
        {
            instance.echoes.Add((Time.time + EchoDelay, pos));
            SpawnHandGhosts(EchoDelay, 0.25f); // 두 손 잔상: 0.3초 뒤 추가 공격 때 퍼지며 사라짐
        }
        if (CoupleRingMaxed)
        {
            int hits = CrossLaser(pos);
            Debug.Log($"[최대 강화] 천하무적우정합체 초강력빔: 맞힌 수 {hits}");
        }
        if (SneakersMaxed)
        {
            instance.dashTimer = DashTime;
            Debug.Log("[최대 강화] 슈퍼울트라와다다 질주: 3초");
        }
    }

    static readonly Collider2D[] buffer = new Collider2D[64];

    /// 지금 손 모양 그대로 반투명 잔상을 남김 (hold 초 유지 → fade 초 동안 커지며 사라짐)
    static void SpawnHandGhosts(float hold, float fade)
    {
        foreach (var hand in FindObjectsOfType<PlayerController>())
        {
            foreach (var src in hand.GetComponentsInChildren<SpriteRenderer>())
            {
                if (!src.enabled || src.sprite == null) continue;
                var go = new GameObject("HandGhost");
                go.transform.SetPositionAndRotation(src.transform.position, src.transform.rotation);
                go.transform.localScale = src.transform.lossyScale;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = src.sprite;
                sr.flipX = src.flipX;
                sr.flipY = src.flipY;
                sr.sortingLayerID = src.sortingLayerID;
                sr.sortingOrder = src.sortingOrder - 1;
                sr.color = new Color(0.6f, 0.9f, 1f, 0.55f);
                go.AddComponent<HandGhost>().Init(hold, fade);
            }
        }
    }

    class HandGhost : MonoBehaviour
    {
        SpriteRenderer sr;
        Color c0;
        Vector3 s0;
        float t, hold, fade;

        public void Init(float hold, float fade)
        {
            this.hold = hold;
            this.fade = Mathf.Max(0.01f, fade);
            sr = GetComponent<SpriteRenderer>();
            c0 = sr.color;
            s0 = transform.localScale;
        }

        void Update()
        {
            t += Time.deltaTime;
            if (t < hold) return;
            float k = (t - hold) / fade;
            if (k >= 1f) { Destroy(gameObject); return; }
            transform.localScale = s0 * (1f + 0.2f * k);
            var c = c0;
            c.a = c0.a * (1f - k);
            sr.color = c;
        }
    }

    static int CrossLaser(Vector2 pos)
    {
        var done = new HashSet<IDamageable>();
        Vector2 horiz = new Vector2(LaserLength * 2f, LaserWidth);
        Vector2 vert = new Vector2(LaserWidth, LaserLength * 2f);
        foreach (var size in new[] { horiz, vert })
        {
            int n = Physics2D.OverlapBoxNonAlloc(pos, size, 0f, buffer);
            for (int i = 0; i < n; i++)
            {
                var t = buffer[i].GetComponentInParent<IDamageable>();
                if (t == null || !done.Add(t)) continue;
                t.TakeDamage(1, DamageSource.Clap);
            }
        }
        Flash.Line(pos + Vector2.left * LaserLength, pos + Vector2.right * LaserLength, LaserWidth, new Color(1f, 0.3f, 0.6f), 0.3f);
        Flash.Line(pos + Vector2.down * LaserLength, pos + Vector2.up * LaserLength, LaserWidth, new Color(1f, 0.3f, 0.6f), 0.3f);
        return done.Count;
    }

    void Update()
    {
        if (giantTimer > 0f) giantTimer -= Time.deltaTime;
        if (dashTimer > 0f) dashTimer -= Time.deltaTime;

        for (int i = echoes.Count - 1; i >= 0; i--)
        {
            if (Time.time < echoes[i].time) continue;
            var p = echoes[i].pos;
            echoes.RemoveAt(i);
            int hits = ClapUtility.DamageInRadius(p, PlayerStats.ClapRange, 1, DamageSource.Clap);
            Flash.Circle(p, PlayerStats.ClapRange, new Color(0.3f, 0.9f, 1f), 0.2f);
            Debug.Log($"[최대 강화] 카페인 99999%: 추가 공격 맞힌 수 {hits}");
        }

        if (Input.GetKeyDown(KeyCode.M) && UpgradeManager.Instance != null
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
            lr.material = Mat;
            lr.startColor = lr.endColor = c;
            lr.startWidth = lr.endWidth = width;
            lr.sortingOrder = 50;
            lr.useWorldSpace = true;
            Object.Destroy(go, life);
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

        public static void Line(Vector2 a, Vector2 b, float width, Color c, float life)
        {
            var lr = Make(c, width, life);
            lr.positionCount = 2;
            lr.SetPosition(0, a);
            lr.SetPosition(1, b);
        }
    }
}
