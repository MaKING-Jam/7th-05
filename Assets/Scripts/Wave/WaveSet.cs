using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 웨이브 순서 목록. Create → Sesco → Wave Set
/// 기획 (노션 12/19 수정본):
///  - 목록(1~8웨이브)은 표 그대로. 4, 8, 12, 16… 웨이브는 특수 웨이브.
///  - 목록 이후 일반 웨이브: 직전 일반 웨이브 + extraPerWave 마리,
///    addOrder 순서(모기 → 초파리 → 딱정벌레 → 말벌 → 바퀴벌레)로 돌아가며 추가.
///  - 목록 이후 특수 웨이브: 대왕 초파리 웨이브 / 대왕 말벌 웨이브가 번갈아 등장.
///    대왕 1 + 일반 3 (초파리 / 말벌). 재등장마다 일반 +4 (초파리) / +3 (말벌), 보스 체력 +bossHpStep.
///  - 특수 웨이브는 시간차 등장 없음, 일반 웨이브 증가량에 영향 없음.
/// </summary>
[CreateAssetMenu(menuName = "Sesco/Wave Set", fileName = "WaveSet")]
public class WaveSet : ScriptableObject
{
    public List<WaveData> waves = new List<WaveData>();

    [Header("목록 이후 일반 웨이브")]
    [Min(0)] public int extraPerWave = 2;
    public MonsterType[] addOrder =
    {
        MonsterType.Mosquito, MonsterType.FruitFly, MonsterType.Beetle, MonsterType.Wasp, MonsterType.Cockroach,
    };

    [Header("특수 웨이브 (대왕 1마리 + 일반 몬스터)")]
    [Tooltip("몇 번째 웨이브마다 특수 웨이브인지 (기획: 일반 3개 클리어 후 → 4)")]
    [Min(2)] public int specialEvery = 4;
    [Tooltip("대왕 초파리와 함께 나오는 일반 초파리 수 (최초 / 재등장마다 증가)")]
    public int fruitFlySwarmStart = 3;
    public int fruitFlySwarmStep = 4;
    [Tooltip("대왕 말벌과 함께 나오는 일반 말벌 수 (최초 / 재등장마다 증가)")]
    public int waspSwarmStart = 3;
    public int waspSwarmStep = 3;
    [Tooltip("재등장마다 보스 체력 증가량 (기획: 증가한다고만 되어 있음 → 임시 1)")]
    public int bossHpStep = 1;

    public struct Composition
    {
        public int[] counts;           // MonsterType 순서
        public int bossHpBonus;        // 보스(대왕) 체력 추가량
        public bool isSpecial;
        public float timeLimit;
        public float initialRatio;
        public float delayedSpawnTime;

        public int Total
        {
            get { int t = 0; foreach (var c in counts) t += c; return t; }
        }
    }

    static int TypeCount => System.Enum.GetValues(typeof(MonsterType)).Length;

    /// index 는 0부터 (화면 표시 웨이브 = index + 1)
    public bool IsSpecial(int index)
    {
        if (index >= 0 && index < waves.Count && waves[index] != null) return waves[index].isSpecial;
        return (index + 1) % specialEvery == 0;
    }

    public Composition Get(int index)
    {
        var comp = new Composition { counts = new int[TypeCount], timeLimit = 60f, initialRatio = 0.6f, delayedSpawnTime = 10f };

        if (index >= 0 && index < waves.Count && waves[index] != null)
            return FromData(waves[index]);

        if (IsSpecial(index))
        {
            // 특수 웨이브 k번째 (1부터): 홀수 = 대왕 초파리, 짝수 = 대왕 말벌. n = 그 보스의 n번째 등장
            int k = (index + 1) / specialEvery;
            int n = k % 2 == 1 ? (k + 1) / 2 : k / 2;
            if (k % 2 == 1)
            {
                comp.counts[(int)MonsterType.GiantFruitFly] = 1;
                comp.counts[(int)MonsterType.FruitFly] = fruitFlySwarmStart + fruitFlySwarmStep * (n - 1);
            }
            else
            {
                comp.counts[(int)MonsterType.GiantWasp] = 1;
                comp.counts[(int)MonsterType.Wasp] = waspSwarmStart + waspSwarmStep * (n - 1);
            }
            comp.bossHpBonus = bossHpStep * (n - 1);
            comp.isSpecial = true;
            comp.initialRatio = 1f;
            return comp;
        }

        // 일반 웨이브: 목록의 마지막 일반 웨이브 기준으로 증가
        int baseIndex = -1;
        for (int i = waves.Count - 1; i >= 0; i--)
            if (waves[i] != null && !waves[i].isSpecial) { baseIndex = i; break; }
        if (baseIndex < 0) return comp;

        comp = FromData(waves[baseIndex]);
        int extraNormals = 0;
        for (int i = baseIndex + 1; i <= index; i++)
            if (!IsSpecial(i)) extraNormals++;

        if (addOrder != null && addOrder.Length > 0)
        {
            int added = extraNormals * extraPerWave;
            for (int k = 0; k < added; k++)
                comp.counts[(int)addOrder[k % addOrder.Length]]++;
        }
        return comp;
    }

    static Composition FromData(WaveData data)
    {
        var comp = new Composition { counts = new int[TypeCount] };
        for (int i = 0; i < comp.counts.Length; i++) comp.counts[i] = data.Count((MonsterType)i);
        comp.isSpecial = data.isSpecial;
        comp.timeLimit = data.timeLimit;
        comp.initialRatio = data.isSpecial ? 1f : data.initialRatio;
        comp.delayedSpawnTime = data.delayedSpawnTime;
        return comp;
    }
}
