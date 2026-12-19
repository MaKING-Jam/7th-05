using UnityEngine;

/// <summary>
/// 임시 몬스터 (조혜민 몬스터가 아직 없는 종류용). 기본 동작은 MonsterBase 그대로.
/// 진짜 몬스터 프리팹이 연결되면 지워도 됨.
/// </summary>
public class PlaceholderMonster : MonsterBase
{
    [SerializeField] MonsterType type = MonsterType.Mosquito;
    public MonsterType Type => type;
}
