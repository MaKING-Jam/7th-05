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
    GameObject overlay, openButton, dialog, result;
    Button resume, retry;
    Text resultTitle, ranking, myRecord;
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
        BuildResult();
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

    void OnEnable()
    {
        game.PauseChanged += Refresh;
        Leaderboard.Updated += OnRanking;
    }

    void OnDisable()
    {
        if (game)
        {
            game.PauseChanged -= Refresh;
        Leaderboard.Updated -= OnRanking;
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
        bool over = game.State == GameState.Result;
        overlay.SetActive(game.CanPause || game.IsPaused || over);
        openButton.SetActive(!game.IsPaused && !over);
        if (result.activeSelf != over)
        {
            result.SetActive(over);
            if (over) { FillResult(); retry.Select(); }
        }
        if (dialog.activeSelf == game.IsPaused) return;
        dialog.SetActive(game.IsPaused);
        if (game.IsPaused) resume.Select();
    }

    // ───────── [김유나] 게임 실패 화면 (Figma 게임 오버: 제목·안내·리더보드·버튼 3개) ─────────
    void BuildResult()
    {
        var blocker = Picture(overlay.transform, "Result", null, Vector2.zero, Vector2.zero);
        result = blocker.gameObject;
        blocker.color = Color.clear;
        blocker.raycastTarget = true;
        blocker.rectTransform.anchorMin = Vector2.zero;
        blocker.rectTransform.anchorMax = Vector2.one;

        var frame = Picture(result.transform, "Panel", panel, Vector2.zero, new Vector2(1480, 956));
        resultTitle = Label(frame.transform, "", 80, new Vector2(0, 354), false);
        resultTitle.horizontalOverflow = HorizontalWrapMode.Overflow;
        Label(frame.transform, "제한 시간 내 모든 벌레를 처치하지 못했어요!", 38, new Vector2(0, 164), true).horizontalOverflow = HorizontalWrapMode.Overflow;
        var box = Picture(frame.transform, "Leaderboard", Resources.Load<Sprite>("UI/Leaderboard_Box"), new Vector2(0, -64), new Vector2(1124, 323));
        ranking = Block(box.transform, new Vector2(-250, 0), new Vector2(560, 280), TextAnchor.MiddleLeft);
        myRecord = Block(box.transform, new Vector2(300, 0), new Vector2(420, 280), TextAnchor.MiddleCenter);
        retry = MakeButton(frame.transform, "다시 시작", redButton, new Vector2(-272, -330), game.RestartGame);
        MakeButton(frame.transform, "시작 화면", creamButton, new Vector2(0, -330), GoToTitle);
        MakeButton(frame.transform, "게임 종료", redButton, new Vector2(272, -330), Quit);
        result.SetActive(false);
    }

    Text Block(Transform parent, Vector2 position, Vector2 size, TextAnchor anchor)
    {
        var text = Label(parent, "", 30, position, true);
        text.rectTransform.sizeDelta = size;
        text.alignment = anchor;
        text.alignByGeometry = false;
        text.lineSpacing = 1.15f;
        return text;
    }

    void OnRanking(System.Collections.Generic.IReadOnlyList<Leaderboard.Entry> _)
    {
        if (result.activeSelf) FillResult();
    }

    /// 순위 상위 5명 + 내 점수·도달 웨이브·순위 (예전 임시 랭킹 화면 정보 그대로)
    void FillResult()
    {
        var r = game.LastResult;
        resultTitle.text = $"WAVE {r.waveReached} FAILED!";
        var top = Leaderboard.Top;
        var sb = new System.Text.StringBuilder();
        if (Leaderboard.IsBusy) sb.Append("순위 불러오는 중...");
        else if (top.Count == 0) sb.Append("아직 기록이 없어요");
        for (int i = 0; !Leaderboard.IsBusy && i < Mathf.Min(5, top.Count); i++)
        {
            var e = top[i];
            bool me = i + 1 == Leaderboard.MyRank && e.score == Leaderboard.MyEntry.score && e.name == Leaderboard.MyEntry.name;
            if (i > 0) sb.Append('\n');
            sb.Append(me ? $"<color=#E2483D>{i + 1}. {e.name}   {e.score}점   W{e.wave}</color>" : $"{i + 1}. {e.name}   {e.score}점   W{e.wave}");
        }
        ranking.text = sb.ToString();
        string rank = !Leaderboard.IsBusy && Leaderboard.MyRank > 0 ? $"\n{Leaderboard.MyRank}위" : "";
        myRecord.text = $"내 점수\n<size=52>{r.score}</size>\n웨이브 {r.waveReached}{rank}\n<size=22>{(Leaderboard.IsOnline ? "온라인 랭킹" : "이 기기 랭킹")}</size>";
    }

    /// 시작 화면(MainMenu 씬)으로. 씬이 빌드에 없으면 기존처럼 게임 씬의 메인 상태로
    void GoToTitle()
    {
        game.ReturnToMain(); // 일시정지 풀고 웨이브·아이템 선택 정리
        if (Application.CanStreamedLevelBeLoaded(TitleScene)) SceneManager.LoadScene(TitleScene);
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

    Text Label(Transform parent, string caption, int size, Vector2 position, bool dark)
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
        if (dark) return label;
        var outline = label.gameObject.AddComponent<Outline>();
        outline.effectColor = Brown;
        outline.effectDistance = new Vector2(1, -1) * (size / 16f);
        return label;
    }

    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#elif UNITY_WEBGL
        // 브라우저 탭은 게임에서 닫을 수 없으므로 시작 화면으로 간다.
        GoToTitle();
#else
        Application.Quit();
#endif
    }
}
