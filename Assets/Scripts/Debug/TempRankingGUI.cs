using UnityEngine;

/// <summary>
/// 임시 이름 입력 + 랭킹 표시 (테스트용, OnGUI). 혜민 정식 UI가 들어오면 이 파일만 지우면 됨.
/// 씬에 둘 것 없음: 자동 생성. 메인 화면에서 이름 칸, 결과 화면에서 상위 10명 표시.
/// shortcut: OnGUI 기본 글꼴이라 WebGL 빌드에선 한글이 안 보이거나 입력이 안 될 수 있음. 정식 UI(TMP + 한글 폰트)로 교체할 것.
/// </summary>
public class TempRankingGUI : MonoBehaviour
{
    const bool Enabled = false; // 정식 이름 입력(NameInputScene)이 생겨서 끔

    string nameInput;

    /// 메인 화면 이름 칸에 글자 치는 중이면 true → 손 이동·박수 막음 (ClapController, PlayerController)
    public static bool IsTyping { get; private set; }
    GUIStyle box, label;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Create()
    {
        if (!Enabled || FindObjectOfType<TempRankingGUI>() != null) return;
        var go = new GameObject("[TempRankingGUI]");
        DontDestroyOnLoad(go);
        go.AddComponent<TempRankingGUI>();
    }

    void Start() => nameInput = Leaderboard.PlayerName == Leaderboard.DefaultName ? "" : Leaderboard.PlayerName;

    void OnGUI()
    {
        var gm = GameManager.Instance;
        if (gm == null) { IsTyping = false; return; }
        box ??= new GUIStyle(GUI.skin.box) { fontSize = 22, alignment = TextAnchor.UpperCenter };
        label ??= new GUIStyle(GUI.skin.label) { fontSize = 20 };

        if (gm.State != GameState.Main && GUIUtility.keyboardControl != 0) GUIUtility.keyboardControl = 0; // 메인 밖에선 이름 칸 포커스 해제
        IsTyping = gm.State == GameState.Main && GUI.GetNameOfFocusedControl() == "tempName";
        if (gm.State == GameState.Main)
        {
            var r = new Rect(Screen.width / 2f - 180, 20, 360, 90);
            GUI.Box(r, "Name (A-Z, 0-9, _ -)", box);
            GUI.SetNextControlName("tempName");
            string next = GUI.TextField(new Rect(r.x + 20, r.y + 40, 320, 36), nameInput ?? "", Leaderboard.MaxNameLength,
                new GUIStyle(GUI.skin.textField) { fontSize = 20 });
            next = Leaderboard.FilterName(next);
            if (next != nameInput) { nameInput = next; Leaderboard.PlayerName = next; }
        }
        // 결과 화면 랭킹은 PauseMenu 게임 실패 화면으로 옮김
    }
}
