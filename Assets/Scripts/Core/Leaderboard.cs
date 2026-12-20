using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// 공유 온라인 랭킹 (Supabase REST). 연결 실패/키 없음 → PlayerPrefs 로컬 랭킹으로 대체.
/// 씬에 따로 둘 것 없음: 게임 오버(GameEvents.GameOver) 때 자동으로 점수 저장 → 랭킹 조회 → Updated 발생.
///
/// UI(혜민) 사용법:
///   이름 입력 화면:  Leaderboard.PlayerName = inputField.text;   (영문·숫자·_ - 만, 최대 12자, 빈칸이면 "Guest")
///                   입력칸에서 다른 글자를 아예 못 치게: inputField.characterLimit = Leaderboard.MaxNameLength;
///                     inputField.onValidateInput = (text, index, c) => Leaderboard.IsNameChar(c) ? c : '\0';
///                   (WebGL 은 한글 입력이 안 돼서 이름은 영어로만 받기로 함)
///   랭킹 화면:      Leaderboard.Updated += list => { ... };      (OnEnable/OnDisable 에서 구독/해제)
///                   list 는 점수 높은 순 상위 TopCount 명. 표시 데이터는 Leaderboard.Top / MyRank / IsOnline 로도 읽을 수 있음
///   게임 오버 아닌 때(메인 화면 등) 랭킹 보기: Leaderboard.Fetch();  → 끝나면 Updated
/// </summary>
public static class Leaderboard
{
    [Serializable]
    public struct Entry
    {
        public string name;
        public int score;
        public int wave;   // 도달 웨이브 (1부터)
    }

    public const int TopCount = 10;
    public const int MaxNameLength = 12;
    public const string DefaultName = "Guest";

    /// 랭킹이 새로 들어옴 (점수 높은 순). 게임 오버 직후엔 방금 점수가 반영된 목록
    public static event Action<IReadOnlyList<Entry>> Updated;

    public static IReadOnlyList<Entry> Top { get; private set; } = new List<Entry>();
    /// 방금 게임의 전체 순위 (1부터). 이번 실행에서 아직 게임 오버 전이면 0
    public static int MyRank { get; private set; }
    /// 방금 게임의 기록 (MyRank 가 0 이 아닐 때만 의미 있음). 목록에서 자기 줄 강조할 때 이름·점수 비교용
    public static Entry MyEntry { get; private set; }
    /// 마지막 결과가 온라인 공유 랭킹이면 true, 로컬(이 기기) 랭킹이면 false
    public static bool IsOnline { get; private set; }
    /// 저장/조회 중이면 true ("불러오는 중..." 표시용)
    public static bool IsBusy { get; private set; }

    const string NameKey = "PlayerName";
    const string LocalKey = "LocalLeaderboard";
    const int LocalKeep = 50;

    public static string PlayerName
    {
        get => CleanName(PlayerPrefs.GetString(NameKey, DefaultName));
        set { PlayerPrefs.SetString(NameKey, CleanName(value)); PlayerPrefs.Save(); }
    }

    /// 이름에 쓸 수 있는 글자: 영문, 숫자, _ -
    public static bool IsNameChar(char c) => (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_' || c == '-';

    /// 허용 안 되는 글자를 빼고 최대 12자로 자름 (빈 문자열 그대로 둠: 입력칸 표시용)
    public static string FilterName(string name)
    {
        var s = new string((name ?? "").Where(IsNameChar).ToArray());
        return s.Length > MaxNameLength ? s.Substring(0, MaxNameLength) : s;
    }

    /// 저장용 이름: FilterName 후 비었으면 "Guest"
    public static string CleanName(string name)
    {
        string s = FilterName(name);
        return s.Length == 0 ? DefaultName : s;
    }

    static bool HasServer => !string.IsNullOrEmpty(LeaderboardConfig.Url) && !string.IsNullOrEmpty(LeaderboardConfig.PublicKey);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        GameEvents.GameOver -= HandleGameOver;
        GameEvents.GameOver += HandleGameOver;
    }

    static void HandleGameOver(GameResult result) => Submit(PlayerName, result.score, result.waveReached);

    /// 점수 저장 후 랭킹 조회. 게임 오버 때 자동으로 불리니 보통 직접 부를 일 없음
    public static void Submit(string name, int score, int wave)
    {
        var entry = new Entry { name = CleanName(name), score = Mathf.Max(0, score), wave = Mathf.Max(1, wave) };
        SaveLocal(entry);
        Runner.Run(SubmitRoutine(entry));
    }

    /// 랭킹만 다시 불러옴 (MyRank 는 그대로)
    public static void Fetch() => Runner.Run(FetchRoutine(null));

    static IEnumerator SubmitRoutine(Entry entry)
    {
        IsBusy = true;
        bool posted = false;
        if (HasServer && DebugFlags.Enabled)
        {
            Debug.Log("[Leaderboard] 디버그 모드: 온라인 랭킹에 저장 안 함 (조회만)");
            yield return FetchRoutine(entry);
            yield break;
        }
        if (HasServer)
        {
            using var req = Request("POST", "", JsonUtility.ToJson(entry));
            req.SetRequestHeader("Prefer", "return=minimal");
            yield return req.SendWebRequest();
            posted = req.result == UnityWebRequest.Result.Success;
            if (!posted) Debug.LogWarning($"[Leaderboard] 점수 저장 실패 → 로컬 랭킹 사용: {req.responseCode} {req.error} {req.downloadHandler?.text}");
        }
        yield return FetchRoutine(entry, posted);
    }

    static IEnumerator FetchRoutine(Entry? mine, bool tryOnline = true)
    {
        IsBusy = true;
        List<Entry> online = null;
        int onlineRank = 0;
        if (HasServer && tryOnline)
        {
            using (var req = Request("GET", $"?select=name,score,wave&order=score.desc,created_at.asc&limit={TopCount}", null))
            {
                yield return req.SendWebRequest();
                if (req.result == UnityWebRequest.Result.Success)
                    online = ParseList(req.downloadHandler.text);
                else
                    Debug.LogWarning($"[Leaderboard] 랭킹 조회 실패 → 로컬 랭킹 사용: {req.responseCode} {req.error}");
            }

            // 내 순위 = 나보다 점수 높은 기록 수 + 1 (Content-Range: 0-0/총개수)
            if (online != null && mine.HasValue)
            {
                using var req = Request("GET", $"?select=score&score=gt.{mine.Value.score}&limit=1", null);
                req.SetRequestHeader("Prefer", "count=exact");
                yield return req.SendWebRequest();
                string range = req.GetResponseHeader("Content-Range");
                if (req.result == UnityWebRequest.Result.Success && range != null && int.TryParse(range.Substring(range.LastIndexOf('/') + 1), out int above))
                    onlineRank = above + 1;
            }
        }

        IsOnline = online != null;
        if (IsOnline)
        {
            Top = online;
            if (mine.HasValue) { MyEntry = mine.Value; MyRank = onlineRank; }
        }
        else
        {
            var local = LoadLocal();
            Top = local.Take(TopCount).ToList();
            if (mine.HasValue) { MyEntry = mine.Value; MyRank = local.Count(e => e.score > mine.Value.score) + 1; }
        }
        IsBusy = false;
        Debug.Log($"[Leaderboard] {(IsOnline ? "온라인" : "로컬")} 랭킹 {Top.Count}명, 내 순위 {MyRank}");
        Updated?.Invoke(Top);
    }

    static UnityWebRequest Request(string method, string query, string body)
    {
        var req = new UnityWebRequest(LeaderboardConfig.Url.TrimEnd('/') + "/rest/v1/" + LeaderboardConfig.Table + query, method)
        {
            downloadHandler = new DownloadHandlerBuffer(),
            timeout = 8,
        };
        if (body != null)
        {
            req.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(body));
            req.SetRequestHeader("Content-Type", "application/json");
        }
        req.SetRequestHeader("apikey", LeaderboardConfig.PublicKey);
        return req;
    }

    // ───────── 로컬 (PlayerPrefs) ─────────

    [Serializable] class EntryList { public List<Entry> items = new List<Entry>(); }

    static List<Entry> ParseList(string json)
    {
        try { return JsonUtility.FromJson<EntryList>("{\"items\":" + json + "}").items ?? new List<Entry>(); }
        catch (Exception e) { Debug.LogWarning($"[Leaderboard] 응답 해석 실패: {e.Message}"); return null; }
    }

    static List<Entry> LoadLocal()
    {
        var list = JsonUtility.FromJson<EntryList>(PlayerPrefs.GetString(LocalKey, "{}"))?.items ?? new List<Entry>();
        return list.OrderByDescending(e => e.score).ToList(); // OrderBy 는 안정 정렬 → 동점이면 먼저 낸 기록이 위
    }

    static void SaveLocal(Entry entry)
    {
        var list = LoadLocal();
        list.Add(entry);
        var keep = new EntryList { items = list.OrderByDescending(e => e.score).Take(LocalKeep).ToList() };
        PlayerPrefs.SetString(LocalKey, JsonUtility.ToJson(keep));
        PlayerPrefs.Save();
    }

    // 정적 클래스에서 코루틴 돌리기용 숨은 오브젝트
    class Runner : MonoBehaviour
    {
        static Runner instance;
        public static void Run(IEnumerator routine)
        {
            if (instance == null)
            {
                var go = new GameObject("[Leaderboard]") { hideFlags = HideFlags.HideAndDontSave };
                UnityEngine.Object.DontDestroyOnLoad(go);
                instance = go.AddComponent<Runner>();
            }
            instance.StartCoroutine(routine);
        }
    }
}
