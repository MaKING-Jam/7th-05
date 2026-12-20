using System.Text;
using TMPro;
using UnityEngine;

/// <summary>
/// 임시 HUD (OnGUI). 진짜 UI 가 생기면 꺼도 됨.
/// F2: 남은 몬스터 전부 처치 (웨이브 클리어 테스트), F3: 다음 웨이브로 건너뛰기 (아이템 선택 중엔 자동 선택)
/// </summary>
public class DebugHUD : MonoBehaviour
{
    [SerializeField] bool show = true;
    [SerializeField] KeyCode killAllKey = KeyCode.F2;
    [SerializeField] KeyCode toggleKey = KeyCode.F1;
    [SerializeField] KeyCode skipWaveKey = KeyCode.F3;

    GUIStyle style;
    ItemSelectView itemSelectView;
    readonly StringBuilder sb = new StringBuilder();

    void Awake() => itemSelectView = FindFirstObjectByType<ItemSelectView>(FindObjectsInactive.Include);

    void Update()
    {
        if (GameManager.Paused) return;
        if (Input.GetKeyDown(KeyCode.R) && GameManager.Instance != null && GameManager.Instance.State == GameState.Result) GameManager.Instance.RestartGame();
        if (!DebugFlags.Enabled) return;
        if (Input.GetKeyDown(toggleKey)) show = !show;
        if (Input.GetKeyDown(killAllKey) && WaveManager.Instance != null) WaveManager.Instance.DebugKillAll();
        if (Input.GetKeyDown(skipWaveKey))
        {
            var um = UpgradeManager.Instance;
            if (um != null && um.IsOffering) um.Choose(Random.Range(0, um.CurrentOffers.Count)); // 아이템 선택 중: 시간 초과처럼 무작위로 고름
            else if (GameManager.Instance != null) GameManager.Instance.DebugSkipWave();
        }
    }

    void OnGUI()
    {
        if (GameManager.Paused) return;
        if (!show || !DebugFlags.Enabled) return;
        var gm = GameManager.Instance;
        var wm = WaveManager.Instance;
        var um = UpgradeManager.Instance;
        if (gm == null) return;
        if (gm.State == GameState.ItemSelect && itemSelectView && itemSelectView.isActiveAndEnabled) return;

        if (style == null)
        {
            style = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(Screen.height / 40f) };
            style.normal.textColor = Color.white;
            style.font = KoreanFont();
        }

        sb.Clear();
        sb.AppendLine($"[{gm.State}]  점수 {gm.Score}  처치 {gm.TotalKills}  콤보 {gm.Combo} x{gm.ComboMultiplier:0.0}");
        if (wm != null)
        {
            int t = Mathf.CeilToInt(wm.TimeRemaining);
            sb.AppendLine($"웨이브 {gm.CurrentWave + 1}{(wm.IsSpecialWave ? " (특수)" : "")}  남은 시간 {t / 60}:{t % 60:00}  몬스터 {wm.RemainingCount}/{wm.TotalThisWave}");
        }
        sb.AppendLine($"쿨타임 {PlayerStats.ClapCooldown:0.00}s (남음 {ClapCooldown.Remaining:0.0})  반경 {PlayerStats.ClapRange:0.00}  손거리 {PlayerStats.MaxHandDistance:0.0}  타이밍 {PlayerStats.TimingWindow:0.00}s  속도 {PlayerStats.HandSpeed:0.0}  손크기 x{PlayerStats.HandScale:0.00}");
        var inv = ItemInventory.Instance;
        if (inv != null)
            sb.AppendLine($"다음 박수 때 생성: 트랩 {inv.GetCount(ConsumableType.Trap)}  거미줄 {inv.GetCount(ConsumableType.Web)}  폭탄 {inv.GetCount(ConsumableType.Bomb)}  [T/Y/U 디버그 생성]");

        switch (gm.State)
        {
            case GameState.Main:
                sb.AppendLine("Enter 또는 박수(클릭)로 시작");
                break;
            case GameState.ItemSelect:
                if (um != null)
                    for (int i = 0; i < um.CurrentOffers.Count; i++)
                    {
                        var u = um.CurrentOffers[i];
                        sb.AppendLine(u.kind == UpgradeKind.Stat
                            ? $"[{i + 1}] {u.displayName} ({um.GetStacks(u)}/{u.maxStacks}) - {u.description}"
                            : $"[{i + 1}] {u.displayName} - {u.description}");
                    }
                sb.AppendLine("카드 위에서 박수 또는 1/2/3 키");
                break;
            case GameState.Result:
                var r = gm.LastResult;
                sb.AppendLine($"게임 오버  최종 점수 {r.score}  도달 웨이브 {r.waveReached}  처치 {r.totalKills}");
                sb.AppendLine("Enter: 메인으로  R: 다시하기");
                break;
        }

        // 웨이브 진행 중에는 상단 중앙의 타이머를 가리지 않도록 하단에 표시한다.
        var content = new GUIContent(sb.ToString());
        var area = new Rect(20, 20, Screen.width - 40, Screen.height - 40);
        if (gm.State == GameState.InGame)
            area.yMin = Mathf.Max(area.yMin, area.yMax - Mathf.Ceil(style.CalcHeight(content, area.width)));
        GUI.Label(area, content, style);

        if (bigStyle == null)
            bigStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(Screen.height / 12f), alignment = TextAnchor.UpperCenter, font = KoreanFont() }; // 폰트가 이미 굵어서 Bold 빼야 안 늘어남

        // 강화 고르기 남은 시간: 화면 위 가운데 크게
        if (gm.State == GameState.ItemSelect && um != null && um.SelectTimeLeft > 0f)
        {
            int s = Mathf.CeilToInt(um.SelectTimeLeft);
            bigStyle.normal.textColor = s <= 5 ? new Color(1f, 0.35f, 0.3f) : Color.white;
            GUI.Label(new Rect(0, Screen.height * 0.04f, Screen.width, Screen.height * 0.15f), $"남은 시간 {s}초", bigStyle);
        }
    }

    GUIStyle bigStyle;

    // 웹 빌드엔 OS 한글 폰트가 없어서 OnGUI 글자가 안 보임 → TMP 기본 폰트(카페24 써라운드)의 원본 ttf 사용
    static Font KoreanFont()
    {
        var fa = TMP_Settings.instance != null ? TMP_Settings.defaultFontAsset : null;
        return fa != null ? fa.sourceFontFile : null;
    }
}
