using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// 웨이브 진행: 몬스터 스폰(60% 즉시, 10초 뒤 나머지 / 특수 웨이브는 전부 즉시), 제한 시간, 클리어/실패 판정.
/// GameManager 가 StartWave(n) 호출 → 결과는 GameEvents.WaveCleared / WaveFailed.
/// 몬스터는 죽을 때 GameEvents.RaiseMonsterKilled 호출 (Destroy 만 돼도 카운트에서는 빠짐).
/// </summary>
public class WaveManager : MonoBehaviour
{
    public static WaveManager Instance { get; private set; }

    [Serializable]
    public class MonsterPrefab
    {
        public MonsterType type;
        public GameObject prefab;
    }

    [Header("데이터")]
    [SerializeField] WaveSet waveSet;
    [Tooltip("종류별 몬스터 프리팹 (조혜민 프리팹 연결)")]
    [SerializeField] List<MonsterPrefab> monsterPrefabs = new List<MonsterPrefab>();
    [Tooltip("종류별 프리팹이 없을 때 쓰는 몬스터")]
    [SerializeField] GameObject defaultMonsterPrefab;

    [Header("피격 이펙트")]
    [SerializeField] ParticleSystem monsterHitEffect;
    [SerializeField] Shader hitFlashShader;
    Material hitFlash;

    [Header("처치 이펙트")]
    [SerializeField] ParticleSystem monsterDeathEffect;
    [SerializeField] int deathEffectSortingOrder = 2;

    [Header("플레이 영역 (몬스터 스폰/이동 범위)")]
    [Tooltip("이 BoxCollider2D 범위 (Is Trigger). 비우면 아래 Rect 사용")]
    [SerializeField] BoxCollider2D playArea;
    [SerializeField] Rect fallbackPlayRect = new Rect(-8.5f, -4.5f, 17f, 9f);
    [SerializeField] Transform monsterParent;

    public bool IsRunning { get; private set; }
    public int CurrentIndex { get; private set; } = -1;
    /// 지금 웨이브가 특수 웨이브(초파리 떼 / 말벌 떼)인지 — UI 표시용
    public bool IsSpecialWave { get; private set; }
    public float TimeLimit { get; private set; }
    public float TimeRemaining { get; private set; }
    public int TotalThisWave { get; private set; }
    public int SpawnedCount { get; private set; }
    public int AliveCount => alive.Count;
    /// 아직 안 나온 몬스터 포함 남은 수
    public int RemainingCount => alive.Count + pendingSplits.Count + Mathf.Max(0, TotalThisWave - SpawnedCount);
    public IReadOnlyList<GameObject> AliveMonsters => alive;

    readonly List<GameObject> alive = new List<GameObject>();
    readonly List<FruitFlySplit> pendingSplits = new List<FruitFlySplit>();
    Coroutine delayedRoutine;
    int lastReported = -1;
    int bossHpBonus; // 특수 웨이브 재등장 시 대왕 몬스터 체력 추가

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
    }

    void OnEnable()
    {
        GameEvents.MonsterKilled += HandleMonsterKilled;
        GameEvents.MonsterSpawned += HandleExternalSpawn;
    }

    void OnDisable()
    {
        GameEvents.MonsterKilled -= HandleMonsterKilled;
        GameEvents.MonsterSpawned -= HandleExternalSpawn;
    }

    public void StartWave(int index)
    {
        StopWave(true);
        if (waveSet == null)
        {
            Debug.LogError("[WaveManager] WaveSet 이 비어 있음. 인스펙터에서 연결하세요.");
            return;
        }

        var comp = waveSet.Get(index);
        CurrentIndex = index;
        IsSpecialWave = comp.isSpecial;
        bossHpBonus = comp.bossHpBonus;
        TimeLimit = comp.timeLimit + PlayerStats.BonusTime;
        TimeRemaining = TimeLimit;
        TotalThisWave = comp.Total;
        SpawnedCount = 0;
        lastReported = -1;
        IsRunning = true;

        // 이번 웨이브 몬스터 목록을 섞어서 앞 60% 즉시, 나머지는 10초 뒤 (특수 웨이브는 전부 즉시)
        var list = new List<MonsterType>();
        for (int t = 0; t < comp.counts.Length; t++)
            for (int i = 0; i < comp.counts[t]; i++) list.Add((MonsterType)t);
        Shuffle(list);

        int immediate = comp.initialRatio >= 1f ? list.Count : Mathf.RoundToInt(list.Count * comp.initialRatio);
        for (int i = 0; i < immediate; i++) Spawn(list[i]);
        if (immediate < list.Count)
            delayedRoutine = StartCoroutine(SpawnLater(list.GetRange(immediate, list.Count - immediate), comp.delayedSpawnTime));

        GameEvents.RaiseWaveStarted(index);
        GameEvents.RaiseTimerChanged(TimeRemaining, TimeLimit);
        ReportCount();
    }

    /// 웨이브 중단. clearMonsters=true 면 남은 몬스터 삭제
    public void StopWave(bool clearMonsters)
    {
        IsRunning = false;
        CancelSplits();
        if (delayedRoutine != null) StopCoroutine(delayedRoutine);
        delayedRoutine = null;
        if (clearMonsters)
        {
            foreach (var m in alive) if (m != null) Destroy(m);
            alive.Clear();
        }
    }

    /// 디버그: 남은 몬스터 즉시 전부 처치 (아직 안 나온 몬스터도)
    public void DebugKillAll()
    {
        CancelSplits();
        if (delayedRoutine != null) { StopCoroutine(delayedRoutine); delayedRoutine = null; }
        SpawnedCount = TotalThisWave;
        foreach (var m in alive.ToArray())
        {
            if (m == null) continue;
            GameEvents.RaiseMonsterKilled(m, 0);
            Destroy(m);
        }
    }

    void CancelSplits()
    {
        foreach (var split in pendingSplits)
        {
            if (!split) continue;
            split.enabled = false;
            Destroy(split.gameObject);
        }
        pendingSplits.Clear();
    }

    void Update()
    {
        if (GameManager.Paused) return;
        if (!IsRunning) return;

        TimeRemaining -= Time.deltaTime;
        GameEvents.RaiseTimerChanged(Mathf.Max(0f, TimeRemaining), TimeLimit);

        alive.RemoveAll(m => m == null); // 이벤트 없이 Destroy 된 몬스터 정리
        if (pendingSplits.Count > 0) pendingSplits.RemoveAll(split => !split || !split.enabled);
        ReportCount();

        if (RemainingCount == 0)
        {
            StopWave(false);
            GameEvents.RaiseWaveCleared(CurrentIndex);
        }
        else if (TimeRemaining <= 0f)
        {
            TimeRemaining = 0f;
            StopWave(false); // 남은 벌레는 실패 연출로 결과 화면까지 남김 → 재시작/메인 갈 때 StartWave·StopWave(true)로 정리
            GameEvents.RaiseWaveFailed(CurrentIndex);
        }
    }

    IEnumerator SpawnLater(List<MonsterType> types, float delay)
    {
        yield return new WaitForSeconds(delay);
        foreach (var t in types) Spawn(t);
        delayedRoutine = null;
    }

    void Spawn(MonsterType type)
    {
        SpawnedCount++;
        var prefab = GetPrefab(type);
        if (prefab == null)
        {
            Debug.LogWarning($"[WaveManager] {type} 프리팹이 없음 (monsterPrefabs / defaultMonsterPrefab 확인)");
            return;
        }
        var go = Instantiate(prefab, RandomPoint(), Quaternion.identity, monsterParent);
        if (bossHpBonus > 0 && (type == MonsterType.GiantFruitFly || type == MonsterType.GiantWasp))
        {
            var mb = go.GetComponent<MonsterBase>();
            if (mb != null) mb.SetMaxHealth(mb.MaxHealth + bossHpBonus);
        }
        alive.Add(go);
        GameEvents.RaiseMonsterSpawned(go);
    }

    GameObject GetPrefab(MonsterType type)
    {
        foreach (var e in monsterPrefabs)
            if (e != null && e.type == type && e.prefab != null) return e.prefab;
        return defaultMonsterPrefab;
    }

    /// 플레이 영역 (몬스터 이동 범위 제한에 사용)
    public Rect PlayRect
    {
        get
        {
            if (playArea == null) return fallbackPlayRect;
            var b = playArea.bounds;
            return new Rect(b.min.x, b.min.y, b.size.x, b.size.y);
        }
    }

    /// 화면 위 가운데 타이머 UI 자리 (1920x1080, 100PPU 월드 좌표). 몬스터·손이 못 들어감 (2차 플테: 타이머를 가림)
    public static readonly Rect NoEntryArea = new Rect(-2.1f, 2.7f, 4.2f, 2.9f); // 중심 기준이라 스프라이트 반 크기만큼 여유

    /// NoEntryArea 안이면 아래 가장자리로 밀어냄
    public static Vector2 PushOutOfNoEntry(Vector2 p)
    {
        if (NoEntryArea.Contains(p)) p.y = NoEntryArea.yMin;
        return p;
    }

    public Vector2 RandomPoint()
    {
        var r = PlayRect;
        return PushOutOfNoEntry(new Vector2(Random.Range(r.xMin, r.xMax), Random.Range(r.yMin, r.yMax)));
    }

    public Material PlayMonsterHit(Vector3 position)
    {
        if (monsterHitEffect)
        {
            var effect = Instantiate(monsterHitEffect, position, monsterHitEffect.transform.rotation);
            effect.transform.localScale *= 0.55f;
            foreach (var particles in effect.GetComponentsInChildren<ParticleSystemRenderer>(true))
                particles.sortingOrder = deathEffectSortingOrder - 1;
        }
        if (!hitFlash && hitFlashShader) hitFlash = new Material(hitFlashShader);
        return hitFlash;
    }

    void OnDestroy()
    {
        if (hitFlash) Destroy(hitFlash);
    }

    void HandleMonsterKilled(GameObject monster, int score)
    {
        if (!alive.Remove(monster) || !monster) return;
        if (monster.TryGetComponent<BigFruitFly>(out var boss) && boss.Split)
        {
            pendingSplits.Add(boss.Split);
            return;
        }
        PlayDeathEffect(monster.transform.position, 1f);
    }

    public void PlayDeathEffect(Vector3 position, float scale)
    {
        if (!monsterDeathEffect) return;

        // 몬스터가 파괴된 뒤에도 처치 위치에서 이펙트가 끝까지 재생되도록 분리한다.
        var effect = Instantiate(monsterDeathEffect, position, monsterDeathEffect.transform.rotation);
        effect.transform.localScale *= scale;
        if (effect.TryGetComponent<ParticleSystemRenderer>(out var renderer))
            renderer.sortingOrder = deathEffectSortingOrder;
    }

    // 초파리 번식 등 몬스터가 직접 만든 몬스터도 클리어 조건에 포함
    void HandleExternalSpawn(GameObject monster)
    {
        if (monster == null || alive.Contains(monster)) return;
        // 시간 초과 뒤(실패 연출·결과 화면)엔 번식을 막아 벌레 수가 계속 불어나지 않게 함
        if (!IsRunning) { Destroy(monster); return; }
        alive.Add(monster);
        TotalThisWave++;
        SpawnedCount++;
    }

    void ReportCount()
    {
        int remaining = RemainingCount;
        if (remaining == lastReported) return;
        lastReported = remaining;
        GameEvents.RaiseMonsterCountChanged(remaining, TotalThisWave);
    }

    static void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    void OnDrawGizmosSelected()
    {
        var r = PlayRect;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(r.center, r.size);
    }
}
