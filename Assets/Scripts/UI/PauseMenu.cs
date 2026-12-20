using UnityEngine;
using UnityEngine.SceneManagement;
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
    GameObject overlay, openButton, dialog, result;
    Button resume, retry;
    Text resultTitle;
    RectTransform rankTable;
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
        Label(frame.transform, "일시 정지", 86, new Vector2(0, 354), false);
        var bug = Picture(frame.transform, "Mosquito", mosquito, new Vector2(0, -12), new Vector2(480, 357));
        bug.rectTransform.localScale = new Vector3(-1, 1, 1);
        resume = MakeButton(frame.transform, "이어 하기", redButton, new Vector2(-272, -296), game.Resume);
        // [김유나] Figma 게임 중단 화면: 이어 하기 / 설정 / 시작 화면
        MakeButton(frame.transform, "설정", creamButton, new Vector2(0, -296), () => { SettingsRequested?.Invoke(); SettingsMenu.Open(); });
        MakeButton(frame.transform, "시작 화면", redButton, new Vector2(272, -296), GoToTitle);
        BuildResult();
        overlay.SetActive(false);
        dialog.SetActive(false);
    }

    void Update()
    {
#if UNITY_EDITOR
        if (openButton) ((RectTransform)openButton.transform).anchoredPosition = pauseButtonPosition;
#endif
        if (Input.GetKeyDown(KeyCode.Escape) && !SettingsMenu.Blocking) // 설정 창이 열려 있으면 ESC 는 설정만 닫음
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
        resultTitle = Label(frame.transform, "", 86, new Vector2(0, 354), false);
        resultTitle.horizontalOverflow = HorizontalWrapMode.Overflow;
        Label(frame.transform, "제한 시간 내 모든 벌레를 처치하지 못했어요!", 38, new Vector2(0, 197), true).horizontalOverflow = HorizontalWrapMode.Overflow;
        // Figma 게임 오버 (1920 기준) × 0.948: 박스 1186x422 @ y378, 표는 박스 정중앙
        var box = Picture(frame.transform, "Leaderboard", Resources.Load<Sprite>("UI/Leaderboard_Box"), new Vector2(0, -46), new Vector2(1124, 362)); // 표 ↔ 안쪽 테두리 위아래 여백 약 30 (Figma 49 에서 줄임)
        box.type = Image.Type.Sliced;
        rankTable = new GameObject("Ranking", typeof(RectTransform)).GetComponent<RectTransform>();
        rankTable.SetParent(box.transform, false);
        rankTable.sizeDelta = new Vector2(TableWidth, 274);
        retry = MakeButton(frame.transform, "다시 시작", redButton, new Vector2(-271, -323), game.RestartGame);
        MakeButton(frame.transform, "시작 화면", creamButton, new Vector2(0, -323), GoToTitle);
        MakeButton(frame.transform, "게임 종료", redButton, new Vector2(271, -323), Quit);
        result.SetActive(false);
    }

    void OnRanking(System.Collections.Generic.IReadOnlyList<Leaderboard.Entry> _)
    {
        if (result.activeSelf) FillResult();
    }

    // ───────── 랭킹 표 (Figma 랭킹 표: 순위 / 닉네임 / 점수, 4줄) ─────────
    // Figma 1920 기준 px × 0.948 (= 패널 1480 / Figma 패널 1561)
    const float TableWidth = 1041, HeaderH = 46.5f, FirstH = 66.4f, RowH = 54;
    static readonly float[] ColWidth = { 269, 503, 269 };
    static readonly Color RankRed = new Color32(228, 64, 54, 255), RankBrown = new Color32(74, 43, 33, 255),
        Line = new Color32(227, 199, 178, 255), FirstBg = new Color32(255, 237, 178, 255), MeBg = new Color32(250, 209, 194, 255);

    /// 4줄: 내가 1~4위면 상위 4명, 아니면 상위 3명 + 4번째 줄에 내 순위 (내 줄은 분홍, 1위 줄은 노랑+왕관)
    void FillResult()
    {
        var r = game.LastResult;
        resultTitle.text = $"WAVE {r.waveReached} FAILED!";
        for (int i = rankTable.childCount - 1; i >= 0; i--) Destroy(rankTable.GetChild(i).gameObject);

        var top = Leaderboard.Top;
        bool ready = !Leaderboard.IsBusy;
        if (!ready || top.Count == 0)
        {
            Cell(rankTable, ready ? "아직 기록이 없어요" : "순위 불러오는 중...", 0, 0, TableWidth, 32, RankBrown);
            return;
        }

        int myRank = Leaderboard.MyRank;
        var rows = new System.Collections.Generic.List<(int rank, Leaderboard.Entry e, bool me)>();
        for (int i = 0; i < Mathf.Min(4, top.Count); i++)
        {
            var e = top[i];
            rows.Add((i + 1, e, i + 1 == myRank && e.score == Leaderboard.MyEntry.score && e.name == Leaderboard.MyEntry.name));
        }
        if (myRank > 4) { if (rows.Count == 4) rows.RemoveAt(3); rows.Add((myRank, Leaderboard.MyEntry, true)); }

        float y = 137; // 표 위쪽 끝 (표 높이 274 의 절반)
        Row(y, HeaderH, 25, RankRed, null, "순위", "닉네임", "점수", false);
        y -= HeaderH;
        bool afterFirst = false; // 1위 줄 바로 아래엔 구분선 없음 (헤더 아래 포함 나머지는 있음)
        foreach (var (rank, e, me) in rows)
        {
            bool first = rank == 1;
            float h = first ? FirstH : RowH;
            if (!afterFirst) Divider(y);
            afterFirst = first;
            Color? bg = first ? FirstBg : me ? MeBg : (Color?)null;
            Row(y, h, first ? 38 : 30, RankBrown, bg, $"{rank}등", e.name, e.score.ToString("N0"), first);
            y -= h;
        }
    }

    void Row(float top, float height, int size, Color color, Color? bg, string rank, string name, string score, bool crown)
    {
        float cy = top - height / 2;
        if (bg.HasValue)
        {
            var back = Picture(rankTable, "Row", Resources.Load<Sprite>("UI/Row_Bg"), new Vector2(0, cy), new Vector2(TableWidth, height));
            back.type = Image.Type.Sliced;
            back.color = bg.Value;
        }
        float x = -TableWidth / 2;
        Cell(rankTable, rank, x + ColWidth[0] / 2, cy, ColWidth[0], size, color);
        x += ColWidth[0];
        var nameText = Cell(rankTable, name, x + ColWidth[1] / 2, cy, ColWidth[1], size, color);
        if (crown)
        {
            // 왕관 + 닉네임을 한 덩어리로 가운데 정렬
            const float cw = 53, gap = 9.5f;
            float w = nameText.preferredWidth, group = cw + gap + w, left = x + ColWidth[1] / 2 - group / 2;
            Picture(rankTable, "Crown", Resources.Load<Sprite>("UI/Crown"), new Vector2(left + cw / 2, cy + 2), new Vector2(cw, 36));
            nameText.rectTransform.anchoredPosition = new Vector2(left + cw + gap + w / 2, cy);
        }
        x += ColWidth[1];
        Cell(rankTable, score, x + ColWidth[2] / 2, cy, ColWidth[2], size, color);
    }

    Text Cell(Transform parent, string text, float x, float y, float width, int size, Color color)
    {
        var t = Label(parent, text, size, new Vector2(x, y), true);
        t.rectTransform.sizeDelta = new Vector2(width, size * 1.6f);
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.color = color;
        return t;
    }

    void Divider(float y)
    {
        var line = Picture(rankTable, "Line", null, new Vector2(0, y), new Vector2(TableWidth, 2));
        line.color = Line;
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
