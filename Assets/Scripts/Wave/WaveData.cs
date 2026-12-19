using UnityEngine;

public enum MonsterType
{
    Mosquito,  // 모기 (기본형)
    FruitFly,  // 초파리 (번식형)
    Beetle,    // 딱정벌레 (방어형)
    Wasp,      // 말벌 (공격형)
}

/// <summary>
/// 웨이브 하나의 설정. Project 창 우클릭 → Create → Sesco → Wave Data
/// </summary>
[CreateAssetMenu(menuName = "Sesco/Wave Data", fileName = "Wave_")]
public class WaveData : ScriptableObject
{
    [Tooltip("제한 시간(초). 기획: 60초")]
    [Min(1)] public float timeLimit = 60f;

    [Header("몬스터 수")]
    [Min(0)] public int mosquito = 5;
    [Min(0)] public int fruitFly;
    [Min(0)] public int beetle;
    [Min(0)] public int wasp;

    [Header("시간차 등장 (2웨이브부터)")]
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
            case MonsterType.Wasp: return wasp;
        }
        return 0;
    }

    public int Total => mosquito + fruitFly + beetle + wasp;
}
