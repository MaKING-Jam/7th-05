/// 디버그 키·HUD 전체 스위치. Sesco → 4. WebGL 빌드 (디버그 없음) 은 SESCO_NO_DEBUG 를 켜서 false 가 됨.
/// 에디터에서 꺼 보려면 Player Settings → Scripting Define Symbols 에 SESCO_NO_DEBUG 추가.
public static class DebugFlags
{
#if SESCO_NO_DEBUG
    public static readonly bool Enabled = false;
#else
    public static readonly bool Enabled = true;
#endif
}
