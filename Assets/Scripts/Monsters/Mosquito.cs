using UnityEngine;

public class Mosquito : MonsterBase
{
    protected override void Awake()
    {
        // 수치는 Mosquito.prefab 인스펙터에서 (체력·속도·점수)
        // MonsterBase의 초기화 실행
        base.Awake();
    }
}
