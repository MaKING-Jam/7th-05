using System;
using System.Collections;
using UnityEngine;

public enum GameState
{
    Main,        // 타이틀
    InGame,      // 웨이브 진행 중
    ItemSelect,  // 웨이브 클리어 후 강화 아이템 선택 (시간 제한 없음)
    Result,      // 게임 오버 → 점수별 엔딩
}

[Serializable]
public class EndingTier
{
    public string title = "엔딩";
    [Tooltip("이 점수 이상이면 이 엔딩")]
    public int minScore;
    public Sprite image;
    [TextArea(2, 4)] public string description;
}

/// <summary>
/// 게임 전체 흐름 (기획서 기준, 웨이브 무한):
///   Main → InGame → (전멸) ItemSelect → InGame(다음 웨이브) → ...
///   시간 초과 시 몬스터가 남아 있으면 → Result (점수별 엔딩)
/// UI 버튼에는 StartGame(), ReturnToMain(), RestartGame() 연결.
/// </summary>
[DefaultExecutionOrder(-100)]
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("참조")]
    [SerializeField] WaveManager waveManager;
    [SerializeField] UpgradeManager upgradeManager;
    [SerializeField] ItemInventory itemInventory;
    [SerializeField] PlayerStats playerStats;

    [Header("상태별로 켜고 끌 오브젝트 (비워도 됨)")]
    [SerializeField] GameObject mainRoot;
    [SerializeField] GameObject inGameRoot;
    [SerializeField] GameObject itemSelectRoot;
    [SerializeField] GameObject resultRoot;

    [Header("엔딩 (점수 낮은 순으로)")]
    [SerializeField] EndingTier[] endings =
    {
        new EndingTier { title = "엔딩 1", minScore = 0 },
        new EndingTier { title = "엔딩 2", minScore = 3000 },
        new EndingTier { title = "엔딩 3", minScore = 8000 },
    };

    [Header("흐름")]
    [Tooltip("웨이브 클리어 후 아이템 선택 화면까지 대기 시간")]
    [SerializeField] float clearDelay = 1.0f;
    [Tooltip("시간 초과 후 결과 화면까지 대기 시간")]
    [SerializeField] float failDelay = 1.5f;
    [Tooltip("메인 화면에서 박수 치면 게임 시작")]
    [SerializeField] bool startByClap = true;
    [Tooltip("메인에서 시작 / 결과에서 메인으로 (임시 키)")]
    [SerializeField] KeyCode startKey = KeyCode.Return;
    [Tooltip("테스트용: 플레이 누르면 바로 게임 시작")]
    [SerializeField] bool skipMainForTesting = false;

    public GameState State { get; private set; } = GameState.Main;
    public int Score { get; private set; }
    public int CurrentWave { get; private set; }   // 0부터 (화면 표시는 +1)
    public int WavesCleared { get; private set; }
    public int TotalKills { get; private set; }
    public GameResult LastResult { get; private set; }
    public EndingTier[] Endings => endings;

    Coroutine pending;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        if (waveManager == null) waveManager = FindObjectOfType<WaveManager>();
        if (upgradeManager == null) upgradeManager = FindObjectOfType<UpgradeManager>();
        if (itemInventory == null) itemInventory = FindObjectOfType<ItemInventory>();
        if (playerStats == null) playerStats = FindObjectOfType<PlayerStats>();
    }

    void OnEnable()
    {
        GameEvents.MonsterKilled += HandleMonsterKilled;
        GameEvents.WaveCleared += HandleWaveCleared;
        GameEvents.WaveFailed += HandleWaveFailed;
        GameEvents.UpgradeChosen += HandleUpgradeChosen;
        GameEvents.Clapped += HandleClapped;
    }

    void OnDisable()
    {
        GameEvents.MonsterKilled -= HandleMonsterKilled;
        GameEvents.WaveCleared -= HandleWaveCleared;
        GameEvents.WaveFailed -= HandleWaveFailed;
        GameEvents.UpgradeChosen -= HandleUpgradeChosen;
        GameEvents.Clapped -= HandleClapped;
    }

    void Start()
    {
        ApplyRoots(State);
        if (skipMainForTesting) StartGame();
        else GameEvents.RaiseStateChanged(State, State);
    }

    void Update()
    {
        if (!Input.GetKeyDown(startKey)) return;
        if (State == GameState.Main) StartGame();
        else if (State == GameState.Result) ReturnToMain();
    }

    // ───────── 공개 API (UI 버튼 연결용) ─────────

    public void StartGame()
    {
        CancelPending();
        Score = 0;
        CurrentWave = 0;
        WavesCleared = 0;
        TotalKills = 0;
        if (playerStats != null) playerStats.ResetAll();
        if (upgradeManager != null) upgradeManager.ResetRun();
        if (itemInventory != null) itemInventory.ResetAll();
        ClapCooldown.ResetCooldown();
        GameEvents.RaiseScoreChanged(Score);

        SetState(GameState.InGame);
        waveManager.StartWave(CurrentWave);
    }

    public void RestartGame() => StartGame();

    public void ReturnToMain()
    {
        CancelPending();
        if (waveManager != null) waveManager.StopWave(true);
        SetState(GameState.Main);
    }

    /// 몬스터 기본 점수 × 점수 배율 (지금 기획엔 배율 아이템 없음 → 1)
    public void AddKillScore(int baseAmount)
    {
        if (baseAmount <= 0) return;
        AddScore(Mathf.RoundToInt(baseAmount * PlayerStats.ScoreMultiplier));
    }

    /// 배율 없이 그대로 더함 (콤보 보너스 등)
    public void AddScore(int amount)
    {
        Score += amount;
        GameEvents.RaiseScoreChanged(Score);
    }

    /// 디버그: 아이템 선택 없이 다음 웨이브로 (특수 웨이브 확인용)
    public void DebugSkipWave()
    {
        if (State != GameState.InGame && State != GameState.ItemSelect) return;
        CancelPending();
        if (upgradeManager != null) upgradeManager.CancelOffer();
        NextWave();
    }

    public int GetEndingIndex(int score)
    {
        int idx = -1;
        if (endings == null) return idx;
        for (int i = 0; i < endings.Length; i++)
            if (endings[i] != null && score >= endings[i].minScore && (idx < 0 || endings[i].minScore >= endings[idx].minScore))
                idx = i;
        return idx;
    }

    // ───────── 이벤트 처리 ─────────

    void HandleClapped(Vector2 pos, bool success)
    {
        if (startByClap && success && State == GameState.Main) StartGame();
    }

    void HandleMonsterKilled(GameObject monster, int score)
    {
        if (State != GameState.InGame) return;
        TotalKills++;
        AddKillScore(score);
    }

    void HandleWaveCleared(int wave)
    {
        if (State != GameState.InGame) return;
        WavesCleared = wave + 1;
        CancelPending();
        pending = StartCoroutine(After(clearDelay, EnterItemSelect));
    }

    void HandleWaveFailed(int wave)
    {
        if (State != GameState.InGame) return;
        CancelPending();
        pending = StartCoroutine(After(failDelay, EndGame));
    }

    void HandleUpgradeChosen(UpgradeData upgrade)
    {
        if (State != GameState.ItemSelect) return;
        NextWave();
    }

    // ───────── 내부 흐름 ─────────

    void EnterItemSelect()
    {
        SetState(GameState.ItemSelect);
        bool offered = upgradeManager != null && upgradeManager.OfferUpgrades();
        if (!offered) NextWave(); // 줄 아이템이 없으면 바로 다음 웨이브
    }

    void NextWave()
    {
        CurrentWave++;
        SetState(GameState.InGame);
        waveManager.StartWave(CurrentWave);
    }

    void EndGame()
    {
        waveManager.StopWave(true);
        int ending = GetEndingIndex(Score);
        LastResult = new GameResult
        {
            score = Score,
            wavesCleared = WavesCleared,
            totalKills = TotalKills,
            endingIndex = ending,
            endingTitle = ending >= 0 ? endings[ending].title : "",
        };
        SetState(GameState.Result);
        GameEvents.RaiseGameOver(LastResult);
    }

    void SetState(GameState next)
    {
        var prev = State;
        State = next;
        ApplyRoots(next);
        GameEvents.RaiseStateChanged(prev, next);
    }

    void ApplyRoots(GameState s)
    {
        if (mainRoot) mainRoot.SetActive(s == GameState.Main);
        if (inGameRoot) inGameRoot.SetActive(s == GameState.InGame || s == GameState.ItemSelect);
        if (itemSelectRoot) itemSelectRoot.SetActive(s == GameState.ItemSelect);
        if (resultRoot) resultRoot.SetActive(s == GameState.Result);
    }

    void CancelPending()
    {
        if (pending != null) StopCoroutine(pending);
        pending = null;
    }

    IEnumerator After(float delay, Action action)
    {
        yield return new WaitForSeconds(delay);
        pending = null;
        action();
    }
}
