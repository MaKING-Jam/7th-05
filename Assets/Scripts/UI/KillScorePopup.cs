using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Screen Space - Overlay 캔버스에서 처치 위치를 기준으로 점수를 띄운다.
public sealed class KillScorePopup : MonoBehaviour
{
    [SerializeField] private Camera worldCamera;
    [SerializeField] private TextMeshProUGUI template;
    [SerializeField, Min(0.05f)] private float duration = 0.85f;
    [SerializeField, Min(0f)] private float rise = 85f;
    [SerializeField] private float verticalOffset = 38f;

    private readonly List<TextMeshProUGUI> labels = new List<TextMeshProUGUI>();

    private void OnEnable()
    {
        GameEvents.KillScoreAwarded += Show;
        GameEvents.StateChanged += Clear;
    }

    private void OnDisable()
    {
        GameEvents.KillScoreAwarded -= Show;
        GameEvents.StateChanged -= Clear;
        HideAll();
    }

    private void Clear(GameState previous, GameState current) => HideAll();

    private void HideAll()
    {
        StopAllCoroutines();
        foreach (var label in labels)
            if (label) label.gameObject.SetActive(false);
    }

    private TextMeshProUGUI GetLabel()
    {
        foreach (var label in labels)
            if (!label.gameObject.activeSelf) return label;

        var instance = Instantiate(template, template.transform.parent);
        labels.Add(instance);
        return instance;
    }

    private void Show(Vector2 position, int amount)
    {
        if (!worldCamera || !template || amount <= 0) return;
        var parent = (RectTransform)template.transform.parent;
        Vector2 screenPoint = worldCamera.WorldToScreenPoint(position);
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screenPoint, null, out var point))
            return;

        var label = GetLabel();
        label.text = $"+{amount:N0}";
        label.gameObject.SetActive(true);
        StartCoroutine(Animate(label, point - parent.rect.center, parent.rect.size));
    }

    private IEnumerator Animate(TextMeshProUGUI label, Vector2 start, Vector2 canvasSize)
    {
        var rect = label.rectTransform;
        Vector2 limit = Vector2.Max(Vector2.zero, (canvasSize - rect.rect.size) * 0.5f);
        start.x = Mathf.Clamp(start.x, -limit.x, limit.x);
        start.y = Mathf.Clamp(start.y + verticalOffset, -limit.y, limit.y);
        float distance = Mathf.Min(rise, limit.y - start.y);

        for (float elapsed = 0; elapsed < duration; elapsed += Time.deltaTime)
        {
            float t = elapsed / duration;
            rect.anchoredPosition = start + Vector2.up * (distance * t * (2f - t));
            rect.localScale = Vector3.one * (1f + 0.18f * Mathf.Sin(Mathf.Clamp01(t * 4f) * Mathf.PI));
            label.alpha = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 1f, t));
            yield return null;
        }
        label.gameObject.SetActive(false);
    }
}
