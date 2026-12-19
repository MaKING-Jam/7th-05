using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 웨이브 순서 목록. Create → Sesco → Wave Set
/// 목록 이후 웨이브(기획: 7웨이브~)는 직전 웨이브 + extraPerWave 마리,
/// addOrder 순서(모기 → 초파리 → 딱정벌레 → 말벌)로 돌아가며 추가.
/// </summary>
[CreateAssetMenu(menuName = "Sesco/Wave Set", fileName = "WaveSet")]
public class WaveSet : ScriptableObject
{
    public List<WaveData> waves = new List<WaveData>();

    [Header("목록 이후 무한 웨이브")]
    [Min(0)] public int extraPerWave = 2;
    public MonsterType[] addOrder = { MonsterType.Mosquito, MonsterType.FruitFly, MonsterType.Beetle, MonsterType.Wasp };

    public struct Composition
    {
        public int[] counts;           // MonsterType 순서
        public float timeLimit;
        public float initialRatio;
        public float delayedSpawnTime;

        public int Total
        {
            get { int t = 0; foreach (var c in counts) t += c; return t; }
        }
    }

    public Composition Get(int index)
    {
        int typeCount = System.Enum.GetValues(typeof(MonsterType)).Length;
        var comp = new Composition { counts = new int[typeCount], timeLimit = 60f, initialRatio = 0.6f, delayedSpawnTime = 10f };
        if (waves.Count == 0) return comp;

        int last = waves.Count - 1;
        var data = waves[Mathf.Clamp(index, 0, last)];
        for (int i = 0; i < typeCount; i++) comp.counts[i] = data.Count((MonsterType)i);
        comp.timeLimit = data.timeLimit;
        comp.initialRatio = data.initialRatio;
        comp.delayedSpawnTime = data.delayedSpawnTime;

        int extraWaves = index - last;
        if (extraWaves > 0 && addOrder != null && addOrder.Length > 0)
        {
            int added = extraWaves * extraPerWave;
            for (int k = 0; k < added; k++)
                comp.counts[(int)addOrder[k % addOrder.Length]]++;
        }
        return comp;
    }
}
