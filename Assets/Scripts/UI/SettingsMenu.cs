using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// [김유나] 설정 창 (Figma '설정 화면'): 배경음·효과음 슬라이더 + [닫기]. 코드로 만들어 시작 화면·게임 씬 둘 다에서 씀.
/// 여는 곳: 일시정지 창 [설정] (PauseMenu), 시작 화면 SettingButton (씬 로드 때 이름으로 찾아 연결 — 씬 수정 없음).
/// 그림·글꼴은 Resources/SettingsMenu 프리팹에 연결돼 있음. 값은 SfxManager.BgmVolume / SfxVolume 에 바로 저장.
/// </summary>
public sealed class SettingsMenu : MonoBehaviour
{
    [SerializeField] Sprite panel, redButton, track, knob, musicIcon, speakerIcon;
    [SerializeField] Font font;

    static SettingsMenu instance;
    static int closedFrame = -1;
    /// 열려 있거나 이번 프레임에 ESC 로 닫힘 → 일시정지 창이 같은 ESC 로 풀리지 않게
    public static bool Blocking => (instance && instance.gameObject.activeSelf) || closedFrame == Time.frameCount;

    static readonly Color Brown = new Color32(98, 32, 24, 255);
    static readonly Color TrackColor = new Color32(199, 182, 182, 255);
    const float K = 996f / 1080f; // Figma(1920x1080) 화면 위치 그대로 (캔버스 1724x996 Expand). 패널 틀만 일시정지 창과 같은 크기

    public static void Open()
    {
        if (!instance)
        {
            var prefab = Resources.Load<SettingsMenu>("SettingsMenu");
            if (!prefab) return;
            instance = Instantiate(prefab);
            instance.Build();
        }
        instance.gameObject.SetActive(true);
        instance.Sync();
    }

    public void Close()
    {
        gameObject.SetActive(false);
        closedFrame = Time.frameCount;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        SceneManager.sceneLoaded += (_, __) => HookMainMenu();
        HookMainMenu();
    }

    /// 시작 화면 SettingButton (OnClick 비어 있음) 에 연결
    static void HookMainMenu()
    {
        foreach (var b in FindObjectsOfType<Button>(true))
            if (b.name == "SettingButton") { b.onClick.RemoveListener(Open); b.onClick.AddListener(Open); }
    }

    Slider bgm, sfx;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) Close();
    }

    void Sync()
    {
        bgm.SetValueWithoutNotify(SfxManager.BgmVolume);
        sfx.SetValueWithoutNotify(SfxManager.SfxVolume);
    }

    void Build()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 150; // 일시정지 창(100) 위, 손 커서(200) 아래
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1724, 996);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        gameObject.AddComponent<GraphicRaycaster>();

        var blocker = Picture(transform, "Blocker", null, Vector2.zero, Vector2.zero);
        blocker.color = Color.clear;
        blocker.raycastTarget = true; // 뒤 버튼 못 누르게
        blocker.rectTransform.anchorMin = Vector2.zero;
        blocker.rectTransform.anchorMax = Vector2.one;

        var frame = Picture(transform, "Panel", panel, Vector2.zero, new Vector2(1480, 956)).transform;
        Label(frame, "설정", 86, new Vector2(0, 354), false);
        Picture(frame, "Music", musicIcon, Figma(428, 403, 175, 178), new Vector2(175, 178) * K);
        Picture(frame, "Speaker", speakerIcon, Figma(428, 597, 175, 179), new Vector2(175, 179) * K);
        bgm = MakeSlider(frame, 476, v => SfxManager.BgmVolume = v);
        sfx = MakeSlider(frame, 667, v => SfxManager.SfxVolume = v);
        sfx.gameObject.AddComponent<PreviewOnRelease>();
        MakeButton(frame, "닫기", Figma(848, 800, 223, 104), Close);
    }

    static Vector2 Figma(float x, float y, float w, float h) => new Vector2((x + w / 2 - 960) * K, (540 - y - h / 2) * K);

    Slider MakeSlider(Transform parent, float trackTop, UnityEngine.Events.UnityAction<float> onChange)
    {
        var knobSize = new Vector2(70, 83) * K;
        var root = new GameObject("Slider", typeof(RectTransform)).GetComponent<RectTransform>();
        root.SetParent(parent, false);
        root.anchoredPosition = Figma(643, trackTop, 828, 37);
        root.sizeDelta = new Vector2(828 * K, knobSize.y);

        var back = Picture(root, "Track", track, Vector2.zero, new Vector2(828 * K, 37 * K));
        back.type = Image.Type.Sliced;
        back.color = TrackColor;
        back.raycastTarget = true; // 막대 아무 데나 눌러도 이동

        var area = new GameObject("Handle Area", typeof(RectTransform)).GetComponent<RectTransform>();
        area.SetParent(root, false);
        area.anchorMin = Vector2.zero;
        area.anchorMax = Vector2.one;
        area.offsetMin = new Vector2(knobSize.x / 2, 0);
        area.offsetMax = new Vector2(-knobSize.x / 2, 0);
        var handle = Picture(area, "Knob", knob, Vector2.zero, new Vector2(knobSize.x, 0));
        handle.raycastTarget = true;

        var slider = root.gameObject.AddComponent<Slider>();
        slider.targetGraphic = handle;
        slider.handleRect = handle.rectTransform;
        slider.direction = Slider.Direction.LeftToRight;
        slider.transition = Selectable.Transition.None;
        slider.navigation = new Navigation { mode = Navigation.Mode.None };
        slider.onValueChanged.AddListener(onChange);
        return slider;
    }

    void MakeButton(Transform parent, string caption, Vector2 position, UnityEngine.Events.UnityAction action)
    {
        var image = Picture(parent, caption, redButton, position, new Vector2(223, 104) * K);
        image.raycastTarget = true;
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.highlightedColor = colors.selectedColor = new Color(1f, .87f, .72f);
        colors.pressedColor = new Color(.8f, .65f, .55f);
        button.colors = colors;
        button.onClick.AddListener(action);
        Label(image.transform, caption, 33, new Vector2(0, 2), false);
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

    /// 효과음 슬라이더를 놓으면 버튼 소리로 미리 듣기
    sealed class PreviewOnRelease : MonoBehaviour, IPointerUpHandler
    {
        public void OnPointerUp(PointerEventData _) => SfxManager.PlayUI("button");
    }
}
