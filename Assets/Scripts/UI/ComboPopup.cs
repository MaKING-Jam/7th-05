using System.Collections;
using TMPro;
using UnityEngine;

[RequireComponent(typeof(TextMeshProUGUI))]
public sealed class ComboPopup : MonoBehaviour
{
    public static int DisplayCount(int combo) => Mathf.Max(0, combo - 1);

    [SerializeField] Camera worldCamera;
    [SerializeField] float verticalOffset = -85f;
    int pendingCombo;
    [SerializeField, Min(0.01f)] float duration = 0.9f;
    [SerializeField, Min(1f)] float popScale = 1.25f;
    [SerializeField, Range(0f, 0.95f)] float fadeStart = 0.6f;

    TextMeshProUGUI label;
    Vector3 baseScale;

    void Awake()
    {
        label = GetComponent<TextMeshProUGUI>();
        baseScale = transform.localScale;
        label.enabled = false;
    }

    void OnEnable()
    {
        GameEvents.ComboChanged += OnComboChanged;
        GameEvents.Clapped += ShowCombo;
        GameEvents.StateChanged += OnStateChanged;
    }

    void OnDisable()
    {
        GameEvents.ComboChanged -= OnComboChanged;
        GameEvents.Clapped -= ShowCombo;
        GameEvents.StateChanged -= OnStateChanged;
        Hide();
    }

    void OnStateChanged(GameState previous, GameState next) => Hide();

    // 콤보가 먼저 확정되고, 이어지는 Clapped에서 박수 중심 좌표가 전달된다.
    void OnComboChanged(int combo, float multiplier)
    {
        Hide();
        pendingCombo = combo;
    }

    void ShowCombo(Vector2 position, bool success)
    {
        int combo = pendingCombo;
        pendingCombo = 0;
        if (!success || combo < 2 || !worldCamera) return;

        var rect = label.rectTransform;
        var canvas = (RectTransform)rect.parent;
        Vector2 screen = worldCamera.WorldToScreenPoint(position);
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, screen, null, out var point))
            return;

        Vector2 limit = Vector2.Max(Vector2.zero, (canvas.rect.size - rect.rect.size * popScale) * 0.5f);
        point = point - canvas.rect.center + Vector2.up * verticalOffset;
        rect.anchoredPosition = Vector2.Min(limit, Vector2.Max(-limit, point));

        string suffix = combo >= 5 ? "!!!" : combo == 4 ? "!!" : "!";
        label.text = $"{DisplayCount(combo)}Combo{suffix}";
        label.enabled = true;
        StartCoroutine(Animate());
    }

    IEnumerator Animate()
    {
        for (float elapsed = 0; elapsed < duration; elapsed += Time.deltaTime)
        {
            float t = elapsed / duration;
            transform.localScale = baseScale * Mathf.SmoothStep(popScale, 1f, t / 0.25f);
            label.alpha = 1f - Mathf.InverseLerp(fadeStart, 1f, t);
            yield return null;
        }
        label.enabled = false;
    }

    void Hide()
    {
        pendingCombo = 0;
        StopAllCoroutines();
        label.enabled = false;
        transform.localScale = baseScale;
    }
}
