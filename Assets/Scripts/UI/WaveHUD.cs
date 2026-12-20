using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class WaveHUD : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private TMP_Text waveText;
    [SerializeField] private GameObject scoreBoard;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private Image timeWarning;
    [SerializeField] private RectTransform timeUpPopup;
    [SerializeField, Min(1)] private int warningSeconds = 10;
    [SerializeField, Range(0f, 1f)] private float maxWarningAlpha = 0.35f;

    private int displayedSeconds = -1;
    private bool inGame;
    private Coroutine popAnimation;
    private static readonly AnimationCurve PopScale = new AnimationCurve(
        new Keyframe(0f, 0.05f, 0f, 7f),
        new Keyframe(0.21f, 1.15f),
        new Keyframe(0.31f, 0.96f),
        new Keyframe(0.40f, 1f));

    private void Awake()
    {
        if (!timeWarning && transform.parent)
        {
            var warning = transform.parent.Find("TimeWarning");
            if (warning) timeWarning = warning.GetComponent<Image>();
        }
        if (!timeWarning)
            Debug.LogWarning("[WaveHUD] Time Warning에 연결할 Image를 찾지 못했습니다.", this);
        gameObject.AddComponent<MaxEffectPopup>();
    }

    private void OnEnable()
    {
        GameEvents.StateChanged += OnStateChanged;
        GameEvents.WaveStarted += ShowWave;
        GameEvents.WaveFailed += ShowTimeUp;
        GameEvents.TimerChanged += ShowTime;
        GameEvents.ScoreChanged += ShowScore;

        var game = GameManager.Instance;
        SetVisible(game != null && game.State == GameState.InGame);
        ShowScore(game != null ? game.Score : 0);
        var wave = WaveManager.Instance;
        if (wave != null && wave.CurrentIndex >= 0)
        {
            ShowWave(wave.CurrentIndex);
            ShowTime(wave.TimeRemaining, wave.TimeLimit);
        }
        if (inGame && game.IsTimeUp) ShowTimeUp(game.CurrentWave);
    }

    private void OnDisable()
    {
        GameEvents.StateChanged -= OnStateChanged;
        GameEvents.WaveStarted -= ShowWave;
        GameEvents.WaveFailed -= ShowTimeUp;
        GameEvents.TimerChanged -= ShowTime;
        GameEvents.ScoreChanged -= ShowScore;
        SetVisible(false);
    }

    private void OnStateChanged(GameState previous, GameState current)
    {
        SetVisible(current == GameState.InGame);
    }

    private void SetVisible(bool visible)
    {
        inGame = visible;
        HideTimeUp();
        if (panel) panel.SetActive(visible);
        if (scoreBoard) scoreBoard.SetActive(visible);
        else if (scoreText) scoreText.gameObject.SetActive(visible);
        if (timeWarning) timeWarning.enabled = false;
        displayedSeconds = -1;
    }

    private void ShowScore(int score)
    {
        scoreText.text = score.ToString();
    }

    private void ShowWave(int index)
    {
        HideTimeUp();
        waveText.text = $"Wave {index + 1}";
    }

    private void ShowTimeUp(int _)
    {
        if (!inGame || !timeUpPopup) return;
        HideTimeUp();
        // 같은 Canvas의 TimeWarning과 점수 팝업 위에 표시한다.
        timeUpPopup.SetAsLastSibling();
        timeUpPopup.gameObject.SetActive(true);
        popAnimation = StartCoroutine(PopTimeUp());
    }

    private IEnumerator PopTimeUp()
    {
        for (float t = 0f; t < 0.4f; t += Time.deltaTime)
        {
            timeUpPopup.localScale = Vector3.one * PopScale.Evaluate(t);
            yield return null;
        }
        timeUpPopup.localScale = Vector3.one;
        popAnimation = null;
    }

    private void HideTimeUp()
    {
        if (popAnimation != null) StopCoroutine(popAnimation);
        popAnimation = null;
        if (timeUpPopup) timeUpPopup.gameObject.SetActive(false);
    }

    private void ShowTime(float remaining, float total)
    {
        // 마지막 1초가 끝나기 전까지 00:00이 표시되지 않도록 올림한다.
        int seconds = Mathf.Max(0, Mathf.CeilToInt(remaining));
        if (displayedSeconds != seconds)
        {
            displayedSeconds = seconds;
            timerText.text = $"{seconds / 60:00}:{seconds % 60:00}";
        }

        // 패널 표시 여부와 관계없이 매 타이머 이벤트에서 경고 상태를 동기화한다.
        if (!timeWarning) return;
        timeWarning.enabled = inGame && warningSeconds > 0 && seconds <= warningSeconds;
        if (!timeWarning.enabled) return;

        // 10초부터 한 단계씩 올리고 마지막 1초 동안 최대 농도를 유지한다.
        int step = warningSeconds - Mathf.Max(1, seconds) + 1;
        Color tint = timeWarning.color;
        tint.a = maxWarningAlpha * step / warningSeconds;
        timeWarning.color = tint;
    }
}
