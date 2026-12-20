/// 디버그 키·HUD 전체 스위치. 켜져 있으면(에디터·디버그판) 온라인 랭킹에 점수를 저장하지 않음 (조회는 함).
/// Sesco → 3. WebGL 빌드 - 일반판 은 SESCO_NO_DEBUG 를 켜서 false 가 됨 (디버그 끔, 온라인 저장 켬).
/// 에디터에서 일반판처럼 보려면 Player Settings → Scripting Define Symbols 에 SESCO_NO_DEBUG 추가.
public static class DebugFlags
{
#if SESCO_NO_DEBUG
    public static readonly bool Enabled = false;
#else
    public static readonly bool Enabled = true;
#endif
}
