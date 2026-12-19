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

    /// 효과음 세트. Pick = 아래 Choice 표대로 소리마다 다른 폴더, Synth/Kenney = 전부 그 폴더. F4 로 바꿔 듣기 (디버그)
    public static string Set = "Pick";
    static readonly string[] Sets = { "Pick", "Synth", "Kenney" };

    /// 소리별로 쓸 폴더 (Resources/Sfx/{폴더}). None = 안 씀. 표에 없는 소리는 Synth.
    /// 2026-12-19 유나 선택 (바탕화면 효과음 고르기 페이지)
    static readonly Dictionary<string, string> Choice = new Dictionary<string, string>
    {
        { "explosion", "Kenney" }, { "monster_spawn", "Kenney" }, { "boss_appear", "Kenney" }, { "stun", "Kenney" },
        { "upgrade_pick", "None" }, { "combo_up", "None" }, { "wave_start", "None" }, { "game_over", "None" },
        { "combo_break", "None" }, { "giant_clap", "None" }, { "web_stick", "None" }, { "game_start", "None" },
        { "restart", "None" }, { "fly_breed", "None" },
    };

    static string FolderFor(string name) => Set != "Pick" ? Set : Choice.TryGetValue(name, out var f) ? f : "Synth";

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
        instance.source.PlayOneShot(clips[Random.Range(0, clips.Length)], volume);
    }

    AudioClip[] Clips(string name)
    {
        string folder = FolderFor(name);
        string key = folder + "/" + name;
        if (cache.TryGetValue(key, out var found)) return found;
        var list = new List<AudioClip>();
        if (folder == "None") return cache[key] = list.ToArray();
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
        LogSet();
    }

    void Update()
    {
        if (!Input.GetKeyDown(KeyCode.F4)) return;
        Set = Sets[(System.Array.IndexOf(Sets, Set) + 1) % Sets.Length];
        LogSet();
        Play("clap");
    }

    static void LogSet() => Debug.Log(Set == "Pick" ? "[Sfx] 효과음 세트: 고른 대로 (소리마다 합성/Kenney/안 씀)" : $"[Sfx] 효과음 세트: 전부 {Set} ({Resources.LoadAll<AudioClip>("Sfx/" + Set).Length}개)");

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

    void OnClapped(Vector2 _, bool success) => Play(success ? "clap" : "clap_fail", success ? 1f : 0.7f);

    // 박수로 잡은 건 여기서 한 번에: 1마리 kill, 2마리 이상 multi_kill_2~5
    void OnClapResolved(int hits, int kills)
    {
        if (kills == 1) Play("kill", 0.8f);
        else if (kills >= 2) Play("multi_kill_" + Mathf.Min(kills, 5));
    }

    void OnSpawned(GameObject go)
    {
        if (go.name.Contains("Giant")) Play("boss_appear");
        else Play("monster_spawn", 0.25f, 0.3f);
    }

    void OnKilled(GameObject go, int __)
    {
        if (go.name.Contains("Giant")) Play("boss_kill");
        else if (!ClapUtility.IsResolving) Play("kill", 0.8f); // 폭탄 등 박수 밖에서 죽은 것
    }

    void OnOffered(IReadOnlyList<UpgradeData> _) => Play("upgrade_cards_open", 0.8f);

    void OnUpgrade(UpgradeData up)
    {
        if (up.kind == UpgradeKind.Stat && PlayerStats.IsMaxed(up.stat)) Play("stat_max");
        else Play("upgrade_pick");
    }

    void OnCombo(int combo, float _)
    {
        if (combo >= 2 && combo > lastCombo) Play("combo_up", 0.5f);
        else if (combo == 0 && lastCombo >= 2) Play("combo_break", 0.7f);
        lastCombo = combo;
    }

    void OnWaveStarted(int _)
    {
        lastTimerSecond = -1;
        Play("wave_start", 0.7f);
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
