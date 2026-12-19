using UnityEngine;

public class Mosquito : MonsterBase
{
    protected override void Awake()
    {
        // 모기 고유 능력치 설정
        maxHealth = 1;
        moveSpeed = 1.8f;
        scoreValue = 100;
        directionChangeInterval = 1.5f;

        // MonsterBase의 초기화 실행
        base.Awake();
    }
}
