using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// [김유나] 배경음. 시작 화면·이름 입력 = main, 게임 씬 = ingame. 씬이 바뀌면 0.5초 크로스페이드, 같은 곡이면 이어서 재생.
/// 음량 = baseVolume × SfxManager.BgmVolume (설정 슬라이더). 결과(실패) 화면에선 조금 줄임. 일시정지 중엔 AudioListener.pause 로 같이 멈춤.
/// </summary>
public class BgmManager : MonoBehaviour
{
    const float BaseVolume = 0.45f;   // 효과음을 묻지 않게
    const float ResultDuck = 0.4f;    // 실패 화면에서 배경음 비율
    const float FadeTime = 0.5f;

    AudioSource a, b;                 // a = 지금 곡, b = 꺼지는 곡
    float fade = 1f, duck = 1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Create()
    {
        var go = new GameObject("BgmManager");
        DontDestroyOnLoad(go);
        go.AddComponent<BgmManager>();
    }

    void Awake()
    {
        a = NewSource();
        b = NewSource();
        SceneManager.activeSceneChanged += (_, s) => Play(s.name);
        GameEvents.StateChanged += (_, next) => duck = next == GameState.Result ? ResultDuck : 1f;
        Play(SceneManager.GetActiveScene().name);
    }

    AudioSource NewSource()
    {
        var s = gameObject.AddComponent<AudioSource>();
        s.loop = true;
        s.playOnAwake = false;
        return s;
    }

    void Play(string scene)
    {
        duck = 1f;
        var clip = Resources.Load<AudioClip>(scene == "GameScene" ? "Bgm/ingame" : "Bgm/main");
        if (!clip || a.clip == clip) return;
        (a, b) = (b, a);
        a.clip = clip;
        a.Play();
        fade = 0f;
    }

    void Update()
    {
        fade = Mathf.MoveTowards(fade, 1f, Time.unscaledDeltaTime / FadeTime);
        float v = BaseVolume * SfxManager.BgmVolume;
        a.volume = Mathf.MoveTowards(a.volume, v * duck * fade, Time.unscaledDeltaTime * 2f);
        b.volume = v * (1f - fade);
        if (fade >= 1f && b.isPlaying) b.Stop();
    }
}
