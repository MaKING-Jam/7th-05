using System;
using System.Collections;
using UnityEngine;

public enum GameState
{
    Main,        // 타이틀
    InGame,      // 웨이브 진행 중
    ItemSelect,  // 웨이브 클리어 후 강화 아이템 선택 (시간 제한 없음)
    Result,      // 게임 오버 → 결과 화면 (점수, 도달 웨이브)
}

/// <summary>
/// 게임 전체 흐름 (기획서 기준, 웨이브 무한):
///   Main → InGame → (전멸) ItemSelect → InGame(다음 웨이브) → ...
///   시간 초과 시 몬스터가 남아 있으면 → Result (점수·도달 웨이브 표시, 엔딩 없음. 다시하기 RestartGame / 메인 ReturnToMain)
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

    [Header("흐름")]
    [Tooltip("웨이브 클리어 후 아이템 선택 화면까지 대기 시간")]
    [SerializeField] float clearDelay = 1.0f;
    [Tooltip("시간 초과 후 결과 화면까지 대기 시간")]
    [SerializeField] float failDelay = 1.5f;
    [Tooltip("[김유나] 아이템 고른 뒤 고른 카드만 보여 주는 시간 (초)")]
    [SerializeField] float pickHoldTime = 1.5f;
    [Tooltip("메인 화면에서 박수 치면 게임 시작")]
    [SerializeField] bool startByClap = true;
    [Tooltip("메인에서 시작 / 결과에서 메인으로 (임시 키)")]
    [SerializeField] KeyCode startKey = KeyCode.Return;
    [Tooltip("테스트용: 플레이 누르면 바로 게임 시작")]
    [SerializeField] bool skipMainForTesting = false;
    [Tooltip("[김유나] 게임 씬이 열리면 바로 1웨이브 (시작 화면·이름 입력은 MainMenu/NameInputScene 이 맡음)")]
    [SerializeField] bool autoStartOnLoad = true;

    public GameState State { get; private set; } = GameState.Main;
    // 정지는 웨이브를 벗어나지 않으므로 StateChanged를 발생시키지 않는다.
    public bool IsPaused { get; private set; }
    public static bool Paused => Instance != null && Instance.IsPaused;
    public bool CanPause => isActiveAndEnabled && !IsPaused && ((State == GameState.InGame && !IsTimeUp && pending == null) || State == GameState.ItemSelect); // [김유나] 아이템 고를 때도 일시정지
    public event Action PauseChanged;
    float previousScale;
    bool previousAudioPause;

    public void Pause()
    {
        if (!CanPause) return;
        previousScale = Time.timeScale;
        previousAudioPause = AudioListener.pause;
        IsPaused = true;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        PauseChanged?.Invoke();
    }

    public void Resume()
    {
        if (!IsPaused) return;
        IsPaused = false;
        Time.timeScale = previousScale;
        AudioListener.pause = previousAudioPause;
        PauseChanged?.Invoke();
    }
    public int Score { get; private set; }
    public int CurrentWave { get; private set; }   // 0부터 (화면 표시는 +1)
    public int WavesCleared { get; private set; }
    public int TotalKills { get; private set; }
    public GameResult LastResult { get; private set; }
    /// 시간 초과 → 결과 화면까지 (failDelay) 동안 true. 이때는 몬스터 정지, 점수 없음, "시간 초과!" 표시
    public bool IsTimeUp { get; private set; }
    /// 연속 타격 수 (기획: 박수로 몬스터를 맞힐 때마다 +1, 박수 실패 시 0, 시간 제한 없음)
    public int Combo { get; private set; }
    public float ComboMultiplier => ComboMultiplierFor(Combo);

    Coroutine pending;
    float resultTime; // 결과 화면 들어간 시각 (P2 박수 키 Enter 로 바로 넘어가지 않게)
    int clapKillScore; // 박수 처리 중 모은 처치 점수 (ClapResolved 때 콤보 배율 적용)
    Vector2 clapKillPositionSum;

    /// 콤보 1 → 1.0, 2 → 1.2 … 6 이상 → 2.0
    public static float ComboMultiplierFor(int combo) => Mathf.Min(2f, 1f + 0.2f * Mathf.Max(0, combo - 1));

    /// 동시 처치 보너스 (기획 표: 2마리 +200, 3마리 +400, 4마리 +600, 5마리 이상 +1000. 6마리 이상도 1000)
    public static int MultiKillBonusFor(int kills)
    {
        if (kills < 2) return 0;
        if (kills >= 5) return 1000;
        return 200 * (kills - 1);
    }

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
        GameEvents.ClapResolved += HandleClapResolved;
    }

    void OnDisable()
    {
        Resume();
        GameEvents.MonsterKilled -= HandleMonsterKilled;
        GameEvents.WaveCleared -= HandleWaveCleared;
        GameEvents.WaveFailed -= HandleWaveFailed;
        GameEvents.UpgradeChosen -= HandleUpgradeChosen;
        GameEvents.Clapped -= HandleClapped;
        GameEvents.ClapResolved -= HandleClapResolved;
    }

    void Start()
    {
        ApplyRoots(State);
        if (skipMainForTesting || autoStartOnLoad) StartGame();
        else GameEvents.RaiseStateChanged(State, State);
    }

    void Update()
    {
        // 시작 화면 씬 흐름에선 Enter(=2P 박수)로 결과 화면이 넘어가 빈 메인 상태가 되지 않게. 결과 화면은 버튼으로만
        if (autoStartOnLoad || !Input.GetKeyDown(startKey)) return;
        if (State == GameState.Result && Time.unscaledTime - resultTime < 1f) return; // 박수 치던 Enter 로 결과를 건너뛰지 않게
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
        clapKillScore = 0;
        clapKillPositionSum = Vector2.zero;
        SetCombo(0);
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
        if (upgradeManager != null) upgradeManager.CancelOffer(); // [김유나] 아이템 고르다 메인으로 가면 카드·타이머 정리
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

    // ───────── 이벤트 처리 ─────────

    void HandleClapped(Vector2 pos, bool success)
    {
        if (startByClap && success && State == GameState.Main) StartGame();
    }

    void HandleMonsterKilled(GameObject monster, int score)
    {
        if (State != GameState.InGame || IsTimeUp) return;
        TotalKills++;
        // 박수로 처치 → 모았다가 콤보 배율 적용. 폭탄 등 박수 밖 처치 → 배율 없이 바로
        if (ClapUtility.IsResolving)
        {
            clapKillScore += score;
            if (monster != null) clapKillPositionSum += (Vector2)monster.transform.position;
            return;
        }

        int previousScore = Score;
        AddKillScore(score);
        if (monster != null && Score > previousScore)
            GameEvents.RaiseKillScoreAwarded(monster.transform.position, Score - previousScore);
    }

    /// 박수 한 번 처리 끝: 콤보 갱신 → (처치 점수 합 + 동시 처치 보너스) × 콤보 배율 (기획 12/19 점수 공식)
    void HandleClapResolved(int hits, int kills)
    {
        if (State == GameState.InGame && !IsTimeUp)
            SetCombo(hits > 0 ? Combo + 1 : 0);
        AwardChainKills(0, kills, ComboMultiplier);
    }

    // 지연 폭발은 콤보를 올리지 않고 해당 박수의 동시 처치 보너스 차액만 더한다.
    public void AwardChainKills(int previousKills, int kills, float multiplier)
    {
        int killScore = clapKillScore;
        Vector2 positionSum = clapKillPositionSum;
        clapKillScore = 0;
        clapKillPositionSum = Vector2.zero;
        if (State != GameState.InGame || IsTimeUp) return;

        int sum = killScore + MultiKillBonusFor(previousKills + kills) - MultiKillBonusFor(previousKills);
        if (sum <= 0) return;

        int awarded = Mathf.RoundToInt(sum * PlayerStats.ScoreMultiplier * multiplier);
        AddScore(awarded);
        // 보너스와 반올림을 포함한 한 번의 박수 점수를 처치 지점들의 중심에 표시한다.
        if (kills > 0 && awarded > 0)
            GameEvents.RaiseKillScoreAwarded(positionSum / kills, awarded);
    }

    void SetCombo(int combo)
    {
        if (combo == Combo) return;
        Combo = combo;
        GameEvents.RaiseComboChanged(Combo, ComboMultiplier);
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
        IsTimeUp = true;
        CancelPending();
        pending = StartCoroutine(After(failDelay, EndGame));
    }

    void HandleUpgradeChosen(UpgradeData upgrade)
    {
        if (State != GameState.ItemSelect) return;
        CancelPending();
        pending = StartCoroutine(After(pickHoldTime, NextWave)); // 고른 카드만 잠깐 보여 주고 다음 웨이브 (일시정지 중엔 멈춤)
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
        if (upgradeManager != null) upgradeManager.CancelOffer(); // [김유나] 남겨 둔 고른 카드 정리
        CurrentWave++;
        SetState(GameState.InGame);
        waveManager.StartWave(CurrentWave);
    }

    void EndGame()
    {
        waveManager.StopWave(false); // 실패 연출: 벌레는 결과 화면에서도 날아다님 (재시작·메인 갈 때 정리)
        LastResult = new GameResult
        {
            score = Score,
            wavesCleared = WavesCleared,
            totalKills = TotalKills,
            waveReached = CurrentWave + 1,
        };
        resultTime = Time.unscaledTime;
        SetState(GameState.Result);
        GameEvents.RaiseGameOver(LastResult);
    }

    void SetState(GameState next)
    {
        Resume();
        IsTimeUp = false;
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
