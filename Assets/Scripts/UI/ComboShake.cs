using UnityEngine;

// 입력과 팝업 좌표 계산 전에 이전 프레임의 흔들림을 제거한다.
[DefaultExecutionOrder(-1000)]
public sealed class ComboShake : MonoBehaviour
{
    [SerializeField] Camera worldCamera;
    [SerializeField] RectTransform scoreText;
    [SerializeField, Min(1)] int minimumDisplayedCombo = 5;
    [SerializeField, Min(0f)] float cameraStrength = 0.08f;
    [SerializeField, Min(0f)] float scoreStrength = 12f;
    [SerializeField, Min(0f)] float duration = 0.25f;
    [SerializeField, Min(0f)] float frequency = 18f;

    float elapsed;
    bool playing;
    bool applied;
    Vector3 cameraOrigin;
    Vector2 scoreOrigin;

    void OnEnable()
    {
        GameEvents.ComboChanged += OnComboChanged;
        GameEvents.StateChanged += OnStateChanged;
    }

    void OnDisable()
    {
        GameEvents.ComboChanged -= OnComboChanged;
        GameEvents.StateChanged -= OnStateChanged;
        StopShake();
    }

    void OnStateChanged(GameState previous, GameState next) => StopShake();

    void OnComboChanged(int combo, float multiplier)
    {
        StopShake();
        playing = ComboPopup.DisplayCount(combo) >= minimumDisplayedCombo;
        elapsed = 0f;
    }

    void StopShake()
    {
        playing = false;
        Restore();
    }

    void Update() => Restore();

    void Restore()
    {
        if (!applied) return;
        if (worldCamera) worldCamera.transform.position = cameraOrigin;
        if (scoreText) scoreText.anchoredPosition = scoreOrigin;
        applied = false;
    }

    void LateUpdate()
    {
        if (!playing) return;
        if (elapsed >= duration)
        {
            playing = false;
            return;
        }

        float phase = elapsed * frequency * 2f * Mathf.PI;
        float strength = 1f - elapsed / duration;
        Vector2 offset = new Vector2(Mathf.Cos(phase), Mathf.Sin(phase * 1.37f)) * strength;
        if (worldCamera)
        {
            cameraOrigin = worldCamera.transform.position;
            worldCamera.transform.position = cameraOrigin - (Vector3)offset * cameraStrength;
        }
        if (scoreText)
        {
            scoreOrigin = scoreText.anchoredPosition;
            scoreText.anchoredPosition = scoreOrigin + offset * scoreStrength;
        }
        applied = true;
        elapsed += Time.deltaTime;
    }
}
