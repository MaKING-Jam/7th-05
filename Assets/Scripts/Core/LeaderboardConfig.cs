/// <summary>
/// Supabase 연결 정보. 비어 있으면 로컬(이 기기) 랭킹만 씀.
/// PublicKey 는 publishable(anon) 키만 넣을 것: WebGL 빌드에 그대로 들어가 누구나 볼 수 있는 공개 키.
/// DB 쪽 권한(RLS)이 "추가 + 조회만" 이라 이 키로는 기록 수정/삭제 불가.
/// service_role / secret 키는 절대 여기(레포)에 넣지 말 것.
/// </summary>
public static class LeaderboardConfig
{
    public const string Url = "https://vxaeaspmfftufghyvmwp.supabase.co";
    public const string PublicKey = "sb_publishable_JO19FeRRnm1O1hjgDMIi0A_LK6SxRI8"; // 공개 키 (비밀 아님)
    public const string Table = "scores";
}
