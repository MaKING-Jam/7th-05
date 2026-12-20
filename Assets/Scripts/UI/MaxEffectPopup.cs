using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class MaxEffectPopup : MonoBehaviour
{
    const float Duration = 3f;
    readonly Queue<UpgradeData> pending = new();
    CanvasGroup group;
    Image titleImage;
    TextMeshProUGUI fallbackTitle;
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
        if (!upgrade.maxEffectTitleImage && string.IsNullOrWhiteSpace(upgrade.maxEffectTitle)) return;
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
        background.color = new Color(0f, 0f, 0f, .6f);
        var rect = background.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;

        var card = FindFirstObjectByType<UpgradeCard>(FindObjectsInactive.Include);
        var font = card ? card.GetComponentInChildren<TMP_Text>(true)?.font : null;
        var imageObject = new GameObject("Title", typeof(RectTransform));
        imageObject.transform.SetParent(group.transform, false);
        titleImage = imageObject.AddComponent<Image>();
        titleImage.preserveAspect = true;
        titleImage.raycastTarget = false;
        var imageRect = titleImage.rectTransform;
        imageRect.anchorMin = new Vector2(.05f, .24f);
        imageRect.anchorMax = new Vector2(.95f, .76f);
        imageRect.offsetMin = imageRect.offsetMax = Vector2.zero;
        fallbackTitle = CreateText("FallbackTitle", font, 200f, .24f, .76f);
        fallbackTitle.fontStyle = FontStyles.Bold;
        description = CreateText("Description", font, 64f, .02f, .5f);
        description.alignment = TextAlignmentOptions.Top;
        description.faceColor = Color.white;
        description.fontMaterial.EnableKeyword("OUTLINE_ON");
        description.outlineColor = Color.white;
        description.outlineWidth = 0.38f;
        description.UpdateMeshPadding();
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
        label.color = Color.white;
        return label;
    }

    void PositionDescription(Vector2 titleArea)
    {
        const float gap = -6f;
        // 이미지 비율을 유지하면서 생기는 위아래 여백은 제외한다.
        var sprite = titleImage.sprite;
        float height = sprite
            ? Mathf.Min(titleArea.y, titleArea.x * sprite.rect.height / sprite.rect.width)
            : fallbackTitle.GetPreferredValues(fallbackTitle.text, fallbackTitle.rectTransform.rect.width, Mathf.Infinity).y;
        description.rectTransform.offsetMax = new Vector2(0f, -height * .5f - gap);
    }

    IEnumerator Play()
    {
        group.gameObject.SetActive(true);
        while (pending.Count > 0)
        {
            var upgrade = pending.Dequeue();
            titleImage.sprite = upgrade.maxEffectTitleImage;
            titleImage.enabled = titleImage.sprite != null;
            fallbackTitle.enabled = !titleImage.enabled;
            if (fallbackTitle.enabled) fallbackTitle.text = upgrade.maxEffectTitle;
            description.text = upgrade.maxEffectDescription;
            if (upgrade.maxEffectSound) sound.PlayOneShot(upgrade.maxEffectSound);

            float start = Time.time;
            Vector2 lastSize = Vector2.zero;
            while (Time.time - start < Duration)
            {
                Vector2 size = titleImage.rectTransform.rect.size;
                if (size != lastSize)
                {
                    PositionDescription(size);
                    lastSize = size;
                }
                group.alpha = 1f - (Time.time - start) / Duration;
                yield return null;
            }
        }
        group.gameObject.SetActive(false);
        playback = null;
    }
}
