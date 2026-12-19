using UnityEngine;

/// <summary>
/// 트랩/거미줄이 몬스터 이동을 멈출 때 쓰는 상태. 아이템이 자동으로 붙임.
/// MonsterBase 를 상속하지 않는 몬스터라면 이동 코드에서
///   if (MonsterStatus.IsLocked(gameObject)) return;
/// 한 줄만 넣어주면 됨.
/// </summary>
public class MonsterStatus : MonoBehaviour
{
    int locks;

    public bool MovementLocked => locks > 0;

    public void Lock() => locks++;
    public void Unlock() => locks = Mathf.Max(0, locks - 1);

    public static bool IsLocked(GameObject go)
    {
        var s = go.GetComponent<MonsterStatus>();
        return s != null && s.MovementLocked;
    }

    public static MonsterStatus GetOrAdd(GameObject go)
    {
        var s = go.GetComponent<MonsterStatus>();
        return s != null ? s : go.AddComponent<MonsterStatus>();
    }
}
