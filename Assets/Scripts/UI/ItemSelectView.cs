using System.Collections.Generic;
using TMPro;
using UnityEngine;

public sealed class ItemSelectView : MonoBehaviour
{
    [SerializeField] TMP_Text heading;
    [SerializeField] TMP_Text countdown;
    [SerializeField] GameObject clock;
    [SerializeField] Vector2 layoutSize = new Vector2(17f, 10.8f);
    int displayedSeconds;
    Camera view;

    void OnEnable()
    {
        view = Camera.main;
        displayedSeconds = -1;
        GameEvents.UpgradesOffered += OnOffered;
        FitScreen();
    }

    void OnDisable() => GameEvents.UpgradesOffered -= OnOffered;

    void OnOffered(IReadOnlyList<UpgradeData> offers)
    {
        heading.text = $"WAVE {GameManager.Instance.CurrentWave + 1} CLEAR!";
        displayedSeconds = -1;
        RefreshClock();
    }

    void LateUpdate()
    {
        FitScreen();
        RefreshClock();
    }

    void FitScreen()
    {
        if (!view || !view.orthographic) return;
        float height = view.orthographicSize * 2f;
        // 카드와 자식 콜라이더를 같은 비율로 조절한다.
        float scale = Mathf.Min(height / layoutSize.y, height * view.aspect / layoutSize.x);
        if (!Mathf.Approximately(transform.localScale.x, scale))
            transform.localScale = new Vector3(scale, scale, 1f);
    }

    void RefreshClock()
    {
        var manager = UpgradeManager.Instance;
        if (!manager) return;
        int s = Mathf.CeilToInt(manager.SelectTimeLeft);
        if (s == displayedSeconds) return;
        displayedSeconds = s;
        clock.SetActive(s > 0);
        countdown.text = $"{s / 60}:{s % 60:00}";
        countdown.color = s <= 5 ? new Color32(200, 38, 26, 255) : Color.black;
    }
}
