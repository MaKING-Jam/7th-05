using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DefaultExecutionOrder(-90)]
[RequireComponent(typeof(GameManager))]
public sealed class PauseMenu : MonoBehaviour
{
    [SerializeField] Sprite panel, redButton, creamButton, mosquito;
    [SerializeField] Font font;

    GameManager game;
    GameObject overlay, openButton, dialog;
    Button resume;
    const string TitleScene = "MainMenu"; // [김유나] 시작 화면 씬

    /// [김유나] 일시정지 창 [설정] 버튼. 설정 창 담당: PauseMenu.SettingsRequested += 설정창열기; (일시정지는 유지된 상태)
    public static event System.Action SettingsRequested;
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

        var open = MakeButton(overlay.transform, "일시 정지", redButton, Vector2.zero, game.Pause);
        open.navigation = new Navigation { mode = Navigation.Mode.None };
        openButton = open.gameObject;
        var rect = (RectTransform)open.transform;
        rect.anchorMin = rect.anchorMax = Vector2.one;
        rect.anchoredPosition = new Vector2(-135, -75);

        var blocker = Picture(overlay.transform, "Pause dialog", null, Vector2.zero, Vector2.zero);
        dialog = blocker.gameObject;
        blocker.color = Color.clear;
        blocker.raycastTarget = true;
        blocker.rectTransform.anchorMin = Vector2.zero;
        blocker.rectTransform.anchorMax = Vector2.one;

        var frame = Picture(dialog.transform, "Panel", panel, Vector2.zero, new Vector2(1480, 956));
        Label(frame.transform, "일시 정지", 86, new Vector2(0, 354), false);
        var bug = Picture(frame.transform, "Mosquito", mosquito, new Vector2(0, -12), new Vector2(480, 357));
        bug.rectTransform.localScale = new Vector3(-1, 1, 1);
        resume = MakeButton(frame.transform, "이어 하기", redButton, new Vector2(-272, -296), game.Resume);
        // [김유나] Figma 게임 중단 화면: 이어 하기 / 설정 / 시작 화면
        MakeButton(frame.transform, "설정", creamButton, new Vector2(0, -296), () => SettingsRequested?.Invoke());
        MakeButton(frame.transform, "시작 화면", redButton, new Vector2(272, -296), GoToTitle);
        overlay.SetActive(false);
        dialog.SetActive(false);
    }

    void Update()
    {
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
        image.raycastTarget = true;
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.highlightedColor = colors.selectedColor = new Color(1f, .87f, .72f);
        colors.pressedColor = new Color(.8f, .65f, .55f);
        button.colors = colors;
        button.onClick.AddListener(action);
        Label(image.transform, caption, 33, new Vector2(0, 2), sprite == creamButton);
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

    /// 시작 화면(MainMenu 씬)으로. 씬이 빌드에 없으면 기존처럼 게임 씬의 메인 상태로
    void GoToTitle()
    {
        game.ReturnToMain(); // 일시정지 풀고 웨이브·아이템 선택 정리
        if (Application.CanStreamedLevelBeLoaded(TitleScene)) SceneManager.LoadScene(TitleScene);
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
