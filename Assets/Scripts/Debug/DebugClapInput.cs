using UnityEngine;

/// <summary>
/// 테스트용 박수: 마우스 왼쪽 클릭 위치에 박수 (쿨타임 규칙 적용).
/// 씬에 진짜 박수(ClapController)가 있으면 자동으로 꺼짐. (켜 두고 싶으면 keepWithRealClap 체크)
/// </summary>
public class DebugClapInput : MonoBehaviour
{
    [SerializeField] Camera cam;
    [SerializeField] bool drawRange = true;
    [SerializeField] bool keepWithRealClap = false;

    Vector2 lastPos;

    void Awake()
    {
        if (cam == null) cam = Camera.main;
        if (!DebugFlags.Enabled || (!keepWithRealClap && FindObjectOfType<ClapController>() != null)) enabled = false;
    }

    void Update()
    {
        if (GameManager.Paused) return;
        if (cam == null || !Input.GetMouseButtonDown(0)) return;
        if (!ClapCooldown.OnClapKeyPressed()) return; // 쿨타임 중 누르면 쿨타임 초기화
        lastPos = cam.ScreenToWorldPoint(Input.mousePosition);
        ClapUtility.Clap(lastPos, true);
        ClapCooldown.StartCooldown();
    }

    void OnDrawGizmos()
    {
        if (!drawRange || !Application.isPlaying) return;
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(lastPos, PlayerStats.ClapRange);
    }
}
