using UnityEngine;

/// <summary>
/// 임시 이름 입력 + 랭킹 표시 (테스트용, OnGUI). 혜민 정식 UI가 들어오면 이 파일만 지우면 됨.
/// 씬에 둘 것 없음: 자동 생성. 메인 화면에서 이름 칸, 결과 화면에서 상위 10명 표시.
/// shortcut: OnGUI 기본 글꼴이라 WebGL 빌드에선 한글이 안 보이거나 입력이 안 될 수 있음. 정식 UI(TMP + 한글 폰트)로 교체할 것.
/// </summary>
public class TempRankingGUI : MonoBehaviour
{
    const bool Enabled = true; // 정식 UI 나오면 false 또는 파일 삭제

    string nameInput;
    GUIStyle box, label;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Create()
    {
        if (!Enabled || FindObjectOfType<TempRankingGUI>() != null) return;
        var go = new GameObject("[TempRankingGUI]");
        DontDestroyOnLoad(go);
        go.AddComponent<TempRankingGUI>();
    }

    void Start() => nameInput = Leaderboard.PlayerName == "익명" ? "" : Leaderboard.PlayerName;

    void OnGUI()
    {
        var gm = GameManager.Instance;
        if (gm == null) return;
        box ??= new GUIStyle(GUI.skin.box) { fontSize = 22, alignment = TextAnchor.UpperCenter };
        label ??= new GUIStyle(GUI.skin.label) { fontSize = 20 };

        if (gm.State == GameState.Main)
        {
            var r = new Rect(Screen.width / 2f - 180, 20, 360, 90);
            GUI.Box(r, "이름 (임시 입력창)", box);
            GUI.SetNextControlName("tempName");
            string next = GUI.TextField(new Rect(r.x + 20, r.y + 40, 320, 36), nameInput ?? "", Leaderboard.MaxNameLength,
                new GUIStyle(GUI.skin.textField) { fontSize = 20 });
            if (next != nameInput) { nameInput = next; Leaderboard.PlayerName = next; }
        }
        else if (gm.State == GameState.Result)
        {
            var top = Leaderboard.Top;
            var r = new Rect(Screen.width / 2f - 220, 20, 440, 70 + 28 * Mathf.Max(1, top.Count));
            GUI.Box(r, Leaderboard.IsOnline ? "랭킹 (온라인)" : "랭킹 (이 기기)", box);
            float y = r.y + 40;
            if (Leaderboard.IsBusy) GUI.Label(new Rect(r.x + 20, y, 400, 28), "불러오는 중...", label);
            else
                for (int i = 0; i < top.Count; i++, y += 28)
                {
                    var e = top[i];
                    bool me = i + 1 == Leaderboard.MyRank && e.score == Leaderboard.MyEntry.score && e.name == Leaderboard.MyEntry.name;
                    GUI.Label(new Rect(r.x + 20, y, 400, 28), $"{(me ? "▶ " : "")}{i + 1}. {e.name}   {e.score}점   웨이브 {e.wave}", label);
                }
            if (!Leaderboard.IsBusy && Leaderboard.MyRank > 0)
                GUI.Label(new Rect(r.x + 20, r.yMax + 4, 400, 28), $"내 점수 {Leaderboard.MyEntry.score}점 · {Leaderboard.MyRank}위", label);
        }
    }
}
