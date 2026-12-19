using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class MaxEffectPopup : MonoBehaviour
{
    // [김유나] 3차 피드백: 잘 안 보임 → 더 오래 + 화려하게
    const float HoldTime = 2.6f;  // 또렷하게 보이는 시간
    const float FadeTime = 0.5f;
    const float PopTime = 0.25f;  // 처음에 크게 튀어나오는 시간
    const bool Rainbow = false;   // true = 글자마다 무지개색이 흘러감 / false = 노랑→주황 그라데이션
    readonly Queue<UpgradeData> pending = new();
    CanvasGroup group;
    TextMeshProUGUI title;
    TextMeshProUGUI description;
    AudioSource sound;
    Coroutine playback;

    void OnEnable()
    {
        PlayerStats.MaxEffectUnlocked += Show;
        GameEvents.StateChanged += OnStateChanged;
    }

    void OnDisable()
    {
        PlayerStats.MaxEffectUnlocked -= Show;
        GameEvents.StateChanged -= OnStateChanged;
        Clear();
    }

    void OnDestroy()
    {
        if (group) Destroy(group.gameObject);
    }

    void OnStateChanged(GameState previous, GameState next)
    {
        if (next == GameState.Main || next == GameState.Result) Clear();
    }

    void Clear()
    {
        if (playback != null) StopCoroutine(playback);
        playback = null;
        pending.Clear();
        if (sound) sound.Stop();
        if (group) group.gameObject.SetActive(false);
    }

    void Show(UpgradeData upgrade)
    {
        if (string.IsNullOrWhiteSpace(upgrade.maxEffectTitle)) return;
        if (!group) CreatePopup();
        pending.Enqueue(upgrade);
        if (playback == null) playback = StartCoroutine(Play());
    }

    void CreatePopup()
    {
        var go = new GameObject("MaxEffectPopup", typeof(RectTransform));
        go.transform.SetParent(GetComponentInParent<Canvas>().transform, false);
        group = go.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;
        var background = go.AddComponent<Image>();
        background.raycastTarget = false;
        background.color = new Color(0f, 0f, 0f, .55f);
        var rect = background.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;

        var card = FindFirstObjectByType<UpgradeCard>(FindObjectsInactive.Include);
        var font = card ? card.GetComponentInChildren<TMP_Text>(true)?.font : null;
        title = CreateText("Title", font, 200f, .24f, .76f);
        title.fontStyle = FontStyles.Bold;
        // 노랑 → 주황 그라데이션 (Rainbow 면 ApplyRainbow) + 굵은 테두리
        title.color = Color.white; // 그라데이션은 color 에 곱해짐
        title.enableVertexGradient = !Rainbow;
        title.colorGradient = new VertexGradient(
            new Color(1f, .97f, .35f), new Color(1f, .97f, .35f),
            new Color(1f, .45f, .1f), new Color(1f, .3f, .35f));
        title.outlineWidth = .25f;
        title.outlineColor = new Color32(60, 10, 0, 255);
        description = CreateText("Description", font, 64f, .02f, .24f);
        description.color = Color.white;
        description.outlineWidth = .2f;
        description.outlineColor = new Color32(0, 0, 0, 255);
        sound = gameObject.AddComponent<AudioSource>();
        sound.playOnAwake = false;
        sound.spatialBlend = 0f;
    }

    TextMeshProUGUI CreateText(string objectName, TMP_FontAsset font, float size, float bottom, float top)
    {
        var go = new GameObject(objectName, typeof(RectTransform));
        go.transform.SetParent(group.transform, false);
        var label = go.AddComponent<TextMeshProUGUI>();
        if (font) label.font = font;
        var rect = label.rectTransform;
        rect.anchorMin = new Vector2(.02f, bottom);
        rect.anchorMax = new Vector2(.98f, top);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        label.raycastTarget = false;
        label.alignment = TextAlignmentOptions.Center;
        label.enableWordWrapping = true;
        label.enableAutoSizing = false;
        label.fontSize = size;
        label.color = Color.black;
        return label;
    }

    // 글자마다 무지개색, 시간에 따라 흘러감
    void ApplyRainbow(float time)
    {
        title.ForceMeshUpdate();
        var info = title.textInfo;
        for (int i = 0; i < info.characterCount; i++)
        {
            var c = info.characterInfo[i];
            if (!c.isVisible) continue;
            var colors = info.meshInfo[c.materialReferenceIndex].colors32;
            float h = Mathf.Repeat(i * .07f - time * .5f, 1f);
            Color32 top = Color.HSVToRGB(h, .75f, 1f);
            Color32 bottom = Color.HSVToRGB(Mathf.Repeat(h + .06f, 1f), .9f, 1f);
            int v = c.vertexIndex;
            colors[v] = bottom;     // 왼쪽 아래
            colors[v + 1] = top;    // 왼쪽 위
            colors[v + 2] = top;    // 오른쪽 위
            colors[v + 3] = bottom; // 오른쪽 아래
        }
        title.UpdateVertexData(TMP_VertexDataUpdateFlags.Colors32);
    }

    IEnumerator Play()
    {
        group.gameObject.SetActive(true);
        while (pending.Count > 0)
        {
            var upgrade = pending.Dequeue();
            title.text = upgrade.maxEffectTitle;
            description.text = upgrade.maxEffectDescription;
            if (upgrade.maxEffectSound) sound.PlayOneShot(upgrade.maxEffectSound);

            float start = Time.unscaledTime;
            float total = HoldTime + FadeTime;
            while (Time.unscaledTime - start < total)
            {
                float t = Time.unscaledTime - start;
                group.alpha = t < HoldTime ? 1f : 1f - (t - HoldTime) / FadeTime;
                // 튀어나오기 (1.6배 → 1배) + 살짝 숨쉬기
                float pop = t < PopTime ? Mathf.Lerp(1.6f, 1f, 1f - (1f - t / PopTime) * (1f - t / PopTime)) : 1f + Mathf.Sin(t * 8f) * .03f;
                title.rectTransform.localScale = Vector3.one * pop;
                if (Rainbow) ApplyRainbow(t);
                yield return null;
            }
            title.rectTransform.localScale = Vector3.one;
        }
        group.gameObject.SetActive(false);
        playback = null;
    }
}
