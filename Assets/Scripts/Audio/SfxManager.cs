using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 효과음 (김유나). 씬에 안 넣어도 게임 시작 시 자동 생성.
/// 클립은 Assets/Resources/Sfx/{세트}/{이름} 에서 이름으로 불러옴 (없으면 조용히 넘어감).
/// {이름}_v2, {이름}_v3 가 있으면 그중 무작위로 재생 (같은 소리 반복 덜 지루하게).
/// 소리는 GameEvents 와 내 코드(MaxLevelEffects, BombEffect)에만 연결해서 팀원 코드는 안 건드림.
/// 다른 코드에서 바로 쓰기: SfxManager.Play("button")
/// </summary>
public class SfxManager : MonoBehaviour
{
    static SfxManager instance;
    AudioSource source;
    int lastCombo;
    int lastTimerSecond = -1;
    readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();
    readonly Dictionary<string, AudioClip[]> cache = new Dictionary<string, AudioClip[]>();

    /// 효과음 세트 = Resources/Sfx/ 아래 폴더. Pick = 유나가 고른 소리만 모은 폴더 (2026-12-19, 합성/Kenney/Mixkit 섞음, 파일 없는 소리는 안 씀). F4 로 전부 합성/전부 Kenney 와 비교 (디버그)
    public static string Set = "Pick";
    static readonly string[] Sets = { "Pick", "Synth", "Kenney" };
    readonly Dictionary<string, int> lastIndex = new Dictionary<string, int>();

    /// 효과음 음량 0~1 (설정 슬라이더용, PlayerPrefs 에 저장)
    public static float SfxVolume
    {
        get => PlayerPrefs.GetFloat("SfxVolume", 1f);
        set { PlayerPrefs.SetFloat("SfxVolume", Mathf.Clamp01(value)); PlayerPrefs.Save(); if (instance != null) instance.source.volume = SfxVolume; GameEvents.RaiseVolumeChanged(SfxVolume, BgmVolume); }
    }

    /// 배경음 음량 0~1 (설정 슬라이더용, PlayerPrefs 에 저장). BGM 코드는 이 값을 AudioSource.volume 에 곱하고 GameEvents.VolumeChanged 를 구독
    public static float BgmVolume
    {
        get => PlayerPrefs.GetFloat("BgmVolume", 1f);
        set { PlayerPrefs.SetFloat("BgmVolume", Mathf.Clamp01(value)); PlayerPrefs.Save(); GameEvents.RaiseVolumeChanged(SfxVolume, BgmVolume); }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Create()
    {
        if (instance != null) return;
        var go = new GameObject("SfxManager");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<SfxManager>();
    }

    /// minInterval: 같은 소리를 이 시간 안에 또 부르면 무시 (한꺼번에 몰려서 시끄러운 것 방지)
    public static void Play(string name, float volume = 1f, float minInterval = 0.05f)
    {
        if (instance == null) return;
        var clips = instance.Clips(name);
        if (clips.Length == 0) return;
        float now = Time.unscaledTime;
        if (instance.lastPlayed.TryGetValue(name, out var last) && now - last < minInterval) return;
        instance.lastPlayed[name] = now;
        instance.source.pitch = Random.Range(0.95f, 1.05f);
        // 2개 이상이면 바로 전과 다른 걸로
        int i = Random.Range(0, clips.Length);
        if (clips.Length > 1 && instance.lastIndex.TryGetValue(name, out var prev) && i == prev) i = (i + 1 + Random.Range(0, clips.Length - 1)) % clips.Length;
        instance.lastIndex[name] = i;
        instance.source.PlayOneShot(clips[i], volume);
    }

    /// 메뉴 버튼 소리: 일시정지(AudioListener.pause) 중에도 나게 따로 재생
    public static void PlayUI(string name)
    {
        if (instance == null) return;
        var clips = instance.Clips(name);
        if (clips.Length > 0) instance.uiSource.PlayOneShot(clips[0], SfxVolume);
    }
    AudioSource uiSource;

    // ───────── 반복 소리 (기 모으기 "우오오옹") ─────────
    AudioSource loopSource;
    string loopName;
    float loopStart, loopRise, loopMax, loopVolume;
    bool loopActive; // StartLoop ~ StopLoop 사이 (최대 시간이 지나 소리가 끝나도 다시 안 켜지게)
    const float LoopFadeOut = 0.25f;

    /// 반복 재생 시작 (이미 켜져 있으면 그대로). rise 초 동안 음이 올라가고, maxTime 초 뒤 서서히 꺼짐
    public static void StartLoop(string name, float volume = 0.6f, float rise = 1.5f, float maxTime = 1.5f)
    {
        if (instance == null) return;
        if (instance.loopActive && instance.loopName == name) return;
        var clips = instance.Clips(name);
        if (clips.Length == 0) return;
        var s = instance.loopSource;
        s.clip = clips[0];
        instance.loopVolume = SfxVolume * volume;
        s.volume = instance.loopVolume;
        s.pitch = 1f;
        instance.loopName = name;
        instance.loopStart = Time.unscaledTime;
        instance.loopRise = rise;
        instance.loopMax = maxTime;
        instance.loopActive = true;
        s.Play();
    }

    /// 반복 소리 끝. 소리가 실제로 나고 있었으면 true
    public static bool StopLoop(string name)
    {
        if (instance == null || !instance.loopActive || instance.loopName != name) return false;
        instance.loopActive = false;
        bool playing = instance.loopSource.isPlaying;
        instance.loopSource.Stop();
        return playing;
    }

    void LateUpdate()
    {
        if (loopSource == null || !loopSource.isPlaying) return;
        float elapsed = Time.unscaledTime - loopStart;
        // 우오오옹: 1 → 1.6 으로 음이 올라가며 기가 모이는 느낌
        float t = loopRise > 0f ? Mathf.Clamp01(elapsed / loopRise) : 1f;
        loopSource.pitch = Mathf.Lerp(1f, 1.6f, t * (2f - t));
        // 최대 시간(1.5초) 지나면 서서히 꺼짐
        if (loopMax > 0f && elapsed > loopMax - LoopFadeOut)
        {
            float k = Mathf.Clamp01((loopMax - elapsed) / LoopFadeOut);
            loopSource.volume = loopVolume * k;
            if (k <= 0f) loopSource.Stop();
        }
    }

    // 효과음 세트와 무관하게 프리팹에 지정된 클립을 재생한다.
    public static void PlayClip(AudioClip clip)
    {
        if (!instance || !clip) return;
        instance.source.pitch = 1f;
        instance.source.PlayOneShot(clip);
    }

    AudioClip[] Clips(string name)
    {
        string key = Set + "/" + name;
        if (cache.TryGetValue(key, out var found)) return found;
        var list = new List<AudioClip>();
        var main = Resources.Load<AudioClip>("Sfx/" + key);
        if (main != null) list.Add(main);
        for (int v = 2; ; v++)
        {
            var c = Resources.Load<AudioClip>($"Sfx/{key}_v{v}");
            if (c == null) break;
            list.Add(c);
        }
        return cache[key] = list.ToArray();
    }

    void Awake()
    {
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.volume = SfxVolume;
        uiSource = gameObject.AddComponent<AudioSource>();
        uiSource.playOnAwake = false;
        uiSource.ignoreListenerPause = true;
        loopSource = gameObject.AddComponent<AudioSource>();
        loopSource.playOnAwake = false;
        loopSource.loop = true;
        LogSet();
    }

    void Update()
    {
        if (!DebugFlags.Enabled || !Input.GetKeyDown(KeyCode.F4)) return;
        Set = Sets[(System.Array.IndexOf(Sets, Set) + 1) % Sets.Length];
        LogSet();
        Play("clap");
    }

    static void LogSet() => Debug.Log(Set == "Pick" ? $"[Sfx] 효과음 세트: 고른 대로 ({Resources.LoadAll<AudioClip>("Sfx/Pick").Length}개)" : $"[Sfx] 효과음 세트: 전부 {Set} ({Resources.LoadAll<AudioClip>("Sfx/" + Set).Length}개)");

    void OnEnable()
    {
        GameEvents.StateChanged += OnState;
        GameEvents.Clapped += OnClapped;
        GameEvents.ClapResolved += OnClapResolved;
        GameEvents.MonsterSpawned += OnSpawned;
        GameEvents.MonsterKilled += OnKilled;
        GameEvents.UpgradesOffered += OnOffered;
        GameEvents.UpgradeChosen += OnUpgrade;
        GameEvents.ComboChanged += OnCombo;
        GameEvents.WaveStarted += OnWaveStarted;
        GameEvents.TimerChanged += OnTimer;
        GameEvents.WaveCleared += OnWaveCleared;
        GameEvents.GameOver += OnGameOver;
        GameEvents.ItemUsed += OnItemUsed;
    }

    void OnDisable()
    {
        GameEvents.StateChanged -= OnState;
        GameEvents.Clapped -= OnClapped;
        GameEvents.ClapResolved -= OnClapResolved;
        GameEvents.MonsterSpawned -= OnSpawned;
        GameEvents.MonsterKilled -= OnKilled;
        GameEvents.UpgradesOffered -= OnOffered;
        GameEvents.UpgradeChosen -= OnUpgrade;
        GameEvents.ComboChanged -= OnCombo;
        GameEvents.WaveStarted -= OnWaveStarted;
        GameEvents.TimerChanged -= OnTimer;
        GameEvents.WaveCleared -= OnWaveCleared;
        GameEvents.GameOver -= OnGameOver;
        GameEvents.ItemUsed -= OnItemUsed;
    }

    void OnState(GameState from, GameState to)
    {
        if (to != GameState.InGame) return;
        if (from == GameState.Main) Play("game_start");
        else if (from == GameState.Result) Play("restart");
    }

    // 성공 박수 소리는 ClapController 가 입력 순간에 냄 (여기는 손 닿는 순간이라 늦음). 진짜 박수가 없는 디버그 박수만 여기서
    void OnClapped(Vector2 _, bool success)
    {
        if (!success) Play("clap_fail");
        else if (FindObjectOfType<ClapController>() == null) Play("clap", 1.6f); // [김유나] 박수 소리 키움
    }

    // 박수로 잡은 건 여기서 한 번에: 1마리 kill, 2마리 이상 multi_kill_2~5
    void OnClapResolved(int hits, int kills)
    {
        if (kills == 1) Play("kill");
        else if (kills >= 2) Play("multi_kill_" + Mathf.Min(kills, 5));
    }

    void OnSpawned(GameObject go)
    {
        if (IsBoss(go)) Play("boss_appear");
        else if (go && go.TryGetComponent<FruitFly>(out var fly) && fly.IsNewborn)
        {
            if (!fly.IsSplitting) Play("item_use", 0.8f);
        }
        else Play("monster_spawn", 1f, 0.3f);
    }

    static bool IsBoss(GameObject go) => go != null && (go.GetComponent<BigFruitFly>() != null || go.GetComponent<BigWasp>() != null || go.name.Contains("Giant"));

    void OnKilled(GameObject go, int __)
    {
        if (go && go.TryGetComponent<BigFruitFly>(out var boss) && boss.Split) return;
        if (IsBoss(go)) Play("boss_kill");
        else if (!ClapUtility.IsResolving) Play("kill"); // 폭탄 등 박수 밖에서 죽은 것
    }

    void OnOffered(IReadOnlyList<UpgradeData> _) => Play("upgrade_cards_open");

    void OnUpgrade(UpgradeData up)
    {
        if (up.kind == UpgradeKind.Stat && PlayerStats.IsMaxed(up.stat)) Play("stat_max");
        else Play("upgrade_pick");
    }

    void OnCombo(int combo, float _)
    {
        if (combo >= 2 && combo > lastCombo) Play("combo_up");
        else if (combo == 0 && lastCombo >= 2) Play("combo_break");
        lastCombo = combo;
    }

    void OnWaveStarted(int _)
    {
        lastTimerSecond = -1;
        Play("wave_start");
    }

    // 남은 10초부터 1초마다 째깍, 마지막 3초는 더 센 소리
    void OnTimer(float remaining, float total)
    {
        int s = Mathf.CeilToInt(remaining);
        if (s == lastTimerSecond || s <= 0 || s > 10) { lastTimerSecond = s; return; }
        lastTimerSecond = s;
        Play(s <= 3 ? "timer_last3" : "timer_tick", 0.6f);
    }

    void OnWaveCleared(int _) => Play("wave_clear");
    void OnGameOver(GameResult _) => Play("game_over");

    void OnItemUsed(ConsumableType type, Vector2 __)
    {
        switch (type)
        {
            case ConsumableType.Trap: Play("trap_catch"); break;
            case ConsumableType.Web: Play("web_stick"); break;
            default: Play("item_use"); break; // 폭탄은 깔 때 '뿅', 터질 때 bomb_explode
        }
    }
}
