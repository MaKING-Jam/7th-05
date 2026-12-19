using UnityEngine;

/// <summary>
/// 테스트용 박수: 마우스 왼쪽 클릭 위치에 박수 (쿨타임 규칙 적용).
/// 김지선의 2인 손 입력이 들어오면 이 컴포넌트는 끄거나 지우면 됨.
/// </summary>
public class DebugClapInput : MonoBehaviour
{
    [SerializeField] Camera cam;
    [SerializeField] bool drawRange = true;

    Vector2 lastPos;

    void Awake()
    {
        if (cam == null) cam = Camera.main;
    }

    void Update()
    {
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
