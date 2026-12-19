using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 팀 전체가 공유하는 이벤트 허브.
/// 구독: OnEnable 에서 +=, OnDisable 에서 -= 꼭 해제하기.
/// 발생: GameEvents.RaiseXXX(...) 호출.
/// </summary>
public static class GameEvents
{
    // ── 게임 상태 ─────────────────────────────
    /// (이전 상태, 새 상태)
    public static event Action<GameState, GameState> StateChanged;

    // ── 입력 / 박수 (김지선) ───────────────────
    /// 박수 발생. (박수 위치 = 두 손의 중점, 성공 여부)
    /// ClapUtility.Clap() 이 대신 호출해 줌. 이펙트/사운드는 여기 구독.
    public static event Action<Vector2, bool> Clapped;
    /// 박수 한 번의 피해 처리 끝 (맞힌 수, 처치 수). 맞힌 수 0 이면 공격 실패 → 콤보 초기화. Clapped 직전에 발생
    public static event Action<int, int> ClapResolved;

    // ── 몬스터 (조혜민) ────────────────────────
    /// 웨이브 매니저 밖에서 몬스터를 직접 생성했을 때(초파리 번식 등) 호출 → 클리어 조건에 포함됨.
    public static event Action<GameObject> MonsterSpawned;
    /// 몬스터가 죽을 때 반드시 호출. (몬스터 오브젝트, 기본 점수. 번식 초파리는 0)
    public static event Action<GameObject, int> MonsterKilled;

    // ── 웨이브 ────────────────────────────────
    public static event Action<int> WaveStarted;              // 웨이브 번호(0부터)
    public static event Action<float, float> TimerChanged;    // (남은 시간, 전체 시간)
    public static event Action<int, int> MonsterCountChanged; // (남은 몬스터, 이번 웨이브 총 몬스터)
    public static event Action<int> WaveCleared;
    public static event Action<int> WaveFailed;

    // ── 점수 ──────────────────────────────────
    public static event Action<int> ScoreChanged;
    // 처치 점수 정산 위치와 실제 지급량 (누적 점수와 구분)
    public static event Action<Vector2, int> KillScoreAwarded;
    /// 콤보 변경 (콤보 수, 처치 점수 배율). 콤보 UI 용
    public static event Action<int, float> ComboChanged;

    // ── 강화 아이템 ───────────────────────────
    public static event Action<IReadOnlyList<UpgradeData>> UpgradesOffered;
    public static event Action<UpgradeData> UpgradeChosen;
    /// 오브젝트 생성형 아이템(트랩/거미줄/폭탄) 단계 변경 (종류, 단계)
    public static event Action<ConsumableType, int> ItemCountChanged;
    /// 오브젝트 생성형 아이템이 맵에 생성됨 (종류, 위치) — 박수 성공 시 확률로 자동 생성
    public static event Action<ConsumableType, Vector2> ItemUsed;

    // ── 결과 ──────────────────────────────────
    public static event Action<GameResult> GameOver;

    // ── 설정 ──────────────────────────────────
    /// 음량 변경 (효과음 0~1, 배경음 0~1). 값은 SfxManager.SfxVolume / SfxManager.BgmVolume
    public static event Action<float, float> VolumeChanged;

    public static void RaiseStateChanged(GameState prev, GameState next) => StateChanged?.Invoke(prev, next);
    public static void RaiseClapped(Vector2 pos, bool success) => Clapped?.Invoke(pos, success);
    public static void RaiseClapResolved(int hits, int kills) => ClapResolved?.Invoke(hits, kills);
    public static void RaiseComboChanged(int combo, float multiplier) => ComboChanged?.Invoke(combo, multiplier);
    public static void RaiseMonsterSpawned(GameObject monster) => MonsterSpawned?.Invoke(monster);
    public static void RaiseMonsterKilled(GameObject monster, int score) => MonsterKilled?.Invoke(monster, score);
    public static void RaiseWaveStarted(int wave) => WaveStarted?.Invoke(wave);
    public static void RaiseTimerChanged(float remaining, float total) => TimerChanged?.Invoke(remaining, total);
    public static void RaiseMonsterCountChanged(int alive, int total) => MonsterCountChanged?.Invoke(alive, total);
    public static void RaiseWaveCleared(int wave) => WaveCleared?.Invoke(wave);
    public static void RaiseWaveFailed(int wave) => WaveFailed?.Invoke(wave);
    public static void RaiseScoreChanged(int score) => ScoreChanged?.Invoke(score);
    public static void RaiseKillScoreAwarded(Vector2 position, int amount) => KillScoreAwarded?.Invoke(position, amount);
    public static void RaiseUpgradesOffered(IReadOnlyList<UpgradeData> offers) => UpgradesOffered?.Invoke(offers);
    public static void RaiseUpgradeChosen(UpgradeData upgrade) => UpgradeChosen?.Invoke(upgrade);
    public static void RaiseItemCountChanged(ConsumableType type, int count) => ItemCountChanged?.Invoke(type, count);
    public static void RaiseItemUsed(ConsumableType type, Vector2 pos) => ItemUsed?.Invoke(type, pos);
    public static void RaiseGameOver(GameResult result) => GameOver?.Invoke(result);
    public static void RaiseVolumeChanged(float sfx, float bgm) => VolumeChanged?.Invoke(sfx, bgm);
}

/// 게임 종료 시 결과 (결과 화면/리더보드에서 사용)
[Serializable]
public struct GameResult
{
    public int score;
    public int wavesCleared;   // 클리어한 웨이브 수
    public int totalKills;
    public int waveReached;    // 게임 오버된 웨이브 번호 (1부터)
}
