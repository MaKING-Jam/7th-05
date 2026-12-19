using TMPro;
using UnityEngine;

public sealed class WaveHUD : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private TMP_Text waveText;
    [SerializeField] private TMP_Text scoreText;

    private int displayedSeconds = -1;

    private void OnEnable()
    {
        GameEvents.StateChanged += OnStateChanged;
        GameEvents.WaveStarted += ShowWave;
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
    }

    private void OnDisable()
    {
        GameEvents.StateChanged -= OnStateChanged;
        GameEvents.WaveStarted -= ShowWave;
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
        panel.SetActive(visible);
        scoreText.gameObject.SetActive(visible);
    }

    private void ShowScore(int score)
    {
        scoreText.text = $"Score {score:N0}";
    }

    private void ShowWave(int index)
    {
        waveText.text = $"Wave {index + 1}";
    }

    private void ShowTime(float remaining, float total)
    {
        // 마지막 1초가 끝나기 전까지 00:00이 표시되지 않도록 올림한다.
        int seconds = Mathf.Max(0, Mathf.CeilToInt(remaining));
        if (displayedSeconds == seconds) return;

        displayedSeconds = seconds;
        timerText.text = $"{seconds / 60:00}:{seconds % 60:00}";
    }
}
