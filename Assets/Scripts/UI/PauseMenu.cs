using UnityEngine;
using UnityEngine.UI;

[DefaultExecutionOrder(-90)]
[RequireComponent(typeof(GameManager))]
public sealed class PauseMenu : MonoBehaviour
{
    [SerializeField] Sprite panel, redButton, creamButton, mosquito;
    [SerializeField] Font font;

    [Header("일시 정지 버튼")]
    [SerializeField] Sprite pauseButtonSprite;
    [Tooltip("화면 오른쪽 위에서 버튼 중심까지의 거리입니다. X는 왼쪽, Y는 아래쪽이 음수입니다.")]
    [SerializeField] Vector2 pauseButtonPosition = new Vector2(-135, -75);

    GameManager game;
    GameObject overlay, openButton, dialog;
    Button resume;
    static readonly Color Brown = new Color32(98, 32, 24, 255);

    void Awake()
    {
        game = GetComponent<GameManager>();
        overlay = new GameObject("Pause UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = overlay.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = overlay.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1724, 996);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        var icon = Picture(overlay.transform, "일시 정지", pauseButtonSprite, Vector2.zero, Vector2.zero);
        icon.SetNativeSize();
        var open = BindButton(icon, game.Pause);
        open.navigation = new Navigation { mode = Navigation.Mode.None };
        openButton = open.gameObject;
        var rect = (RectTransform)open.transform;
        rect.anchorMin = rect.anchorMax = Vector2.one;
        rect.anchoredPosition = pauseButtonPosition;

        var blocker = Picture(overlay.transform, "Pause dialog", null, Vector2.zero, Vector2.zero);
        dialog = blocker.gameObject;
        blocker.color = Color.clear;
        blocker.raycastTarget = true;
        blocker.rectTransform.anchorMin = Vector2.zero;
        blocker.rectTransform.anchorMax = Vector2.one;

        var frame = Picture(dialog.transform, "Panel", panel, Vector2.zero, new Vector2(1480, 956));
        Label(frame.transform, "일시 정지", 86, new Vector2(0, 318), false);
        var bug = Picture(frame.transform, "Mosquito", mosquito, new Vector2(0, -12), new Vector2(480, 357));
        bug.rectTransform.localScale = new Vector3(-1, 1, 1);
        resume = MakeButton(frame.transform, "이어 하기", redButton, new Vector2(-272, -296), game.Resume);
        MakeButton(frame.transform, "메인 화면", creamButton, new Vector2(0, -296), game.ReturnToMain);
        MakeButton(frame.transform, "게임 종료", redButton, new Vector2(272, -296), Quit);
        overlay.SetActive(false);
        dialog.SetActive(false);
    }

    void Update()
    {
#if UNITY_EDITOR
        if (openButton) ((RectTransform)openButton.transform).anchoredPosition = pauseButtonPosition;
#endif
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (game.IsPaused) game.Resume();
            else game.Pause();
        }
        Refresh();
    }

    void OnEnable() => game.PauseChanged += Refresh;

    void OnDisable()
    {
        if (game)
        {
            game.PauseChanged -= Refresh;
            game.Resume();
        }
        // 플레이 종료 시 별도 루트인 overlay가 먼저 파괴될 수 있다.
        if (overlay) overlay.SetActive(false);
    }

    void OnDestroy()
    {
        if (overlay) Destroy(overlay);
    }

    void Refresh()
    {
        if (!overlay || !game) return;
        overlay.SetActive(game.CanPause || game.IsPaused);
        openButton.SetActive(!game.IsPaused);
        if (dialog.activeSelf == game.IsPaused) return;
        dialog.SetActive(game.IsPaused);
        if (game.IsPaused) resume.Select();
    }

    static Image Picture(Transform parent, string name, Sprite sprite, Vector2 position, Vector2 size)
    {
        var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        image.rectTransform.sizeDelta = size;
        image.rectTransform.anchoredPosition = position;
        image.sprite = sprite;
        image.raycastTarget = false;
        return image;
    }

    Button MakeButton(Transform parent, string caption, Sprite sprite, Vector2 position, UnityEngine.Events.UnityAction action)
    {
        var image = Picture(parent, caption, sprite, position, new Vector2(212, sprite == creamButton ? 111 : 98));
        Label(image.transform, caption, 33, new Vector2(0, 2), sprite == creamButton);
        return BindButton(image, action);
    }

    static Button BindButton(Image image, UnityEngine.Events.UnityAction action)
    {
        image.raycastTarget = true;
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.highlightedColor = colors.selectedColor = new Color(1f, .87f, .72f);
        colors.pressedColor = new Color(.8f, .65f, .55f);
        button.colors = colors;
        button.onClick.AddListener(action);
        return button;
    }

    void Label(Transform parent, string caption, int size, Vector2 position, bool dark)
    {
        var label = new GameObject("Label", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        label.transform.SetParent(parent, false);
        label.rectTransform.anchoredPosition = position;
        label.rectTransform.sizeDelta = new Vector2(size * 6, size * 2);
        label.raycastTarget = false;
        label.font = font;
        label.fontSize = size;
        label.alignment = TextAnchor.MiddleCenter;
        label.alignByGeometry = true;
        label.text = caption;
        label.color = dark ? Color.black : Color.white;
        if (dark) return;
        var outline = label.gameObject.AddComponent<Outline>();
        outline.effectColor = Brown;
        outline.effectDistance = new Vector2(1, -1) * (size / 16f);
    }

    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#elif UNITY_WEBGL
        // 브라우저 탭은 게임에서 닫을 수 없으므로 현재 플레이를 종료한다.
        game.ReturnToMain();
#else
        Application.Quit();
#endif
    }
}
