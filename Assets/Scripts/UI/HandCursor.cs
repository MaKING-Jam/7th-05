using UnityEngine;
using System.Collections.Generic;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// [김유나] 시작 화면·일시정지 때 마우스 커서를 오른손 그림으로 (클릭하는 동안은 박수 그림).
/// 씬에 안 붙여도 됨: Resources/HandCursor 프리팹을 게임 시작 때 자동으로 한 번 띄움.
/// 버튼 클릭 자체는 각 씬 EventSystem(StandaloneInputModule)이 처리.
/// </summary>
public class HandCursor : MonoBehaviour
{
    [SerializeField] Sprite hand, handClap;
    [SerializeField] float height = 90f;                              // 1920x1080 기준 px
    [SerializeField] Vector2 handTip = new Vector2(0.33f, 0.92f);     // 클릭 지점 = 손가락 끝 (그림 안 비율)
    [SerializeField] Vector2 clapTip = new Vector2(0.17f, 0.92f);
    [SerializeField] string mainMenuScene = "MainMenu";

    Image image;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        var prefab = Resources.Load<HandCursor>("HandCursor");
        if (prefab == null) return;
        DontDestroyOnLoad(Instantiate(prefab).gameObject);
    }

    void Awake()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200; // 일시정지 메뉴(100)보다 위
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        image = new GameObject("Hand", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(transform, false);
        image.raycastTarget = false; // 커서가 버튼 클릭을 가리지 않게
        image.rectTransform.anchorMin = image.rectTransform.anchorMax = Vector2.zero;
        SetSprite(hand, handTip);
    }

    void SetSprite(Sprite s, Vector2 tip)
    {
        if (s == null || image.sprite == s) return;
        image.sprite = s;
        image.rectTransform.pivot = tip;
        image.rectTransform.sizeDelta = new Vector2(height * s.rect.width / s.rect.height, height);
    }

    bool ShouldShow()
    {
        if (SceneManager.GetActiveScene().name == mainMenuScene) return true;
        var gm = GameManager.Instance;
        return gm != null && (gm.State == GameState.Main || gm.State == GameState.Result || gm.IsPaused);
    }

    void Update()
    {
        bool show = ShouldShow();
        if (image.enabled != show) { image.enabled = show; Cursor.visible = !show; }
        if (ButtonPressed(show) || EscToggledPause()) SfxManager.PlayUI("button");
        if (!show) return;

        bool down = Input.GetMouseButton(0);
        SetSprite(down ? handClap : hand, down ? clapTip : handTip);

        RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, Input.mousePosition, null, out var local);
        image.rectTransform.anchoredPosition = local + ((RectTransform)transform).rect.size * 0.5f;
    }

    static readonly List<RaycastResult> hits = new List<RaycastResult>();

    /// 이번 프레임에 버튼을 눌렀는지. 마우스 클릭은 언제나(게임 중 일시정지 버튼 포함),
    /// Enter/Space 는 손 커서가 보일 때만 (게임 중 Enter = 박수 키)
    static bool ButtonPressed(bool show)
    {
        var es = EventSystem.current;
        if (es == null) return false;
        if (Input.GetMouseButtonDown(0))
        {
            hits.Clear();
            es.RaycastAll(new PointerEventData(es) { position = Input.mousePosition }, hits);
            return hits.Count > 0 && IsButton(hits[0].gameObject); // 맨 위에 맞은 것만 (가려진 버튼 X)
        }
        return show && Input.GetButtonDown("Submit") && IsButton(es.currentSelectedGameObject);
    }

    /// ESC 로 일시정지를 열거나 닫음 (PauseMenu 가 ESC 처리, 순서 상관없이 맞게: 막 열렸거나 열 수 있는 상태)
    static bool EscToggledPause()
    {
        var gm = GameManager.Instance;
        return Input.GetKeyDown(KeyCode.Escape) && ((gm != null && (gm.IsPaused || gm.CanPause)) || SettingsMenu.Blocking);
    }

    static bool IsButton(GameObject go)
    {
        var s = go != null ? go.GetComponentInParent<Selectable>() : null;
        return s != null && !(s is Slider) && s.IsInteractable(); // 슬라이더는 소리 X (효과음 슬라이더는 놓을 때 미리 듣기)
    }

    void OnDestroy() => Cursor.visible = true;
}
