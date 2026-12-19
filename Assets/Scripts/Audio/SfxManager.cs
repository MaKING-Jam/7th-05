using UnityEngine;

/// <summary>
/// 효과음 (김유나). 씬에 안 넣어도 게임 시작 시 자동 생성.
/// 클립은 Assets/Resources/Sfx/{이름}.wav 에서 이름으로 불러옴 (없으면 조용히 넘어감).
/// 소리는 GameEvents 에만 연결해서 팀원 코드는 안 건드림.
/// </summary>
public class SfxManager : MonoBehaviour
{
    static SfxManager instance;
    AudioSource source;
    int lastCombo;
    int lastKillFrame = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Create()
    {
        if (instance != null) return;
        var go = new GameObject("SfxManager");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<SfxManager>();
    }

    /// 다른 코드에서도 바로 쓸 수 있게: SfxManager.Play("button")
    public static void Play(string name, float volume = 1f)
    {
        if (instance == null) return;
        var clip = Resources.Load<AudioClip>($"Sfx/{Set}/{name}"); // Resources 가 알아서 캐시
        if (clip == null) return;
        instance.source.pitch = Random.Range(0.95f, 1.05f);
        instance.source.PlayOneShot(clip, volume);
    }

    /// 효과음 세트 = Resources/Sfx/ 아래 폴더 이름 (Synth: 직접 합성, Kenney: 무료 CC0). F4 로 바꿔 듣기
    public static string Set = "Synth";
    static readonly string[] Sets = { "Synth", "Kenney" };

    void Awake()
    {
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        if (Resources.LoadAll<AudioClip>("Sfx/Kenney").Length > 0) Set = "Kenney";
        LogSet();
    }

    void Update()
    {
        if (!Input.GetKeyDown(KeyCode.F4)) return;
        Set = Sets[(System.Array.IndexOf(Sets, Set) + 1) % Sets.Length];
        LogSet();
        Play("clap");
    }

    static void LogSet() => Debug.Log($"[Sfx] 효과음 세트: {Set} ({Resources.LoadAll<AudioClip>("Sfx/" + Set).Length}개)");

    void OnEnable()
    {
        GameEvents.Clapped += OnClapped;
        GameEvents.MonsterKilled += OnKilled;
        GameEvents.UpgradeChosen += OnUpgrade;
        GameEvents.ComboChanged += OnCombo;
        GameEvents.WaveStarted += OnWaveStarted;
        GameEvents.WaveCleared += OnWaveCleared;
        GameEvents.GameOver += OnGameOver;
        GameEvents.ItemUsed += OnItemUsed;
    }

    void OnDisable()
    {
        GameEvents.Clapped -= OnClapped;
        GameEvents.MonsterKilled -= OnKilled;
        GameEvents.UpgradeChosen -= OnUpgrade;
        GameEvents.ComboChanged -= OnCombo;
        GameEvents.WaveStarted -= OnWaveStarted;
        GameEvents.WaveCleared -= OnWaveCleared;
        GameEvents.GameOver -= OnGameOver;
        GameEvents.ItemUsed -= OnItemUsed;
    }

    void OnClapped(Vector2 _, bool success) => Play(success ? "clap" : "clap_fail", success ? 1f : 0.7f);

    void OnKilled(GameObject _, int __)
    {
        // 한 박수로 여러 마리 잡아도 한 번만 (겹치면 너무 시끄러움)
        if (Time.frameCount == lastKillFrame) return;
        lastKillFrame = Time.frameCount;
        Play("kill", 0.8f);
    }

    void OnUpgrade(UpgradeData _) => Play("upgrade_pick");

    void OnCombo(int combo, float _)
    {
        if (combo >= 2 && combo > lastCombo) Play("combo_up", 0.5f);
        lastCombo = combo;
    }

    void OnWaveStarted(int _) => Play("wave_start", 0.7f);
    void OnWaveCleared(int _) => Play("wave_clear");
    void OnGameOver(GameResult _) => Play("game_over");
    void OnItemUsed(ConsumableType _, Vector2 __) => Play("item_use");
}
