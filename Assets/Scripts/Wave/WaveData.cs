using UnityEngine;

/// 직렬화된 값이 바뀌지 않게 새 종류는 항상 맨 뒤에 추가
public enum MonsterType
{
    Mosquito,   // 모기 (기본형)
    FruitFly,   // 초파리 (번식형)
    Beetle,     // 딱정벌레 (방어형)
    Wasp,       // 말벌 (공격형)
    Cockroach,  // 바퀴벌레 (회피형)
    GiantFruitFly, // 대왕 초파리 (특수 웨이브 보스)
    GiantWasp,     // 대왕 말벌 (특수 웨이브 보스)
}

/// <summary>
/// 웨이브 하나의 설정. Project 창 우클릭 → Create → Sesco → Wave Data
/// </summary>
[CreateAssetMenu(menuName = "Sesco/Wave Data", fileName = "Wave_")]
public class WaveData : ScriptableObject
{
    [Tooltip("특수 웨이브 (대왕 초파리 / 대왕 말벌). 전부 즉시 등장")]
    public bool isSpecial;

    [Tooltip("제한 시간(초). 기획: 60초")]
    [Min(1)] public float timeLimit = 60f;

    [Header("몬스터 수")]
    [Min(0)] public int mosquito = 5;
    [Min(0)] public int fruitFly;
    [Min(0)] public int beetle;
    [Min(0)] public int cockroach;
    [Min(0)] public int wasp;
    [Min(0)] public int giantFruitFly;
    [Min(0)] public int giantWasp;

    [Header("시간차 등장 (2웨이브부터, 특수 웨이브 제외)")]
    [Tooltip("시작 직후 등장 비율. 1 = 전부 즉시")]
    [Range(0f, 1f)] public float initialRatio = 0.6f;
    [Tooltip("나머지가 등장하는 시간(초)")]
    [Min(0)] public float delayedSpawnTime = 10f;

    public int Count(MonsterType t)
    {
        switch (t)
        {
            case MonsterType.Mosquito: return mosquito;
            case MonsterType.FruitFly: return fruitFly;
            case MonsterType.Beetle: return beetle;
            case MonsterType.Cockroach: return cockroach;
            case MonsterType.Wasp: return wasp;
            case MonsterType.GiantFruitFly: return giantFruitFly;
            case MonsterType.GiantWasp: return giantWasp;
        }
        return 0;
    }

    public int Total => mosquito + fruitFly + beetle + cockroach + wasp + giantFruitFly + giantWasp;
}
