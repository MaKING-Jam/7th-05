using UnityEngine;

/// [통합 메모 - 김유나] 판정 수치는 PlayerStats(강화 반영), 공격은 ClapUtility.Clap(몬스터 피해 + GameEvents.Clapped),
/// 쿨타임은 ClapCooldown(UI 게이지 공용)과 같이 돌림. 기획: 쿨타임 중 누르면 쿨타임 초기화, 거리 실패도 쿨타임.
public class ClapController : MonoBehaviour
{
    [Header("Players")]
    [SerializeField] private PlayerController p1;
    [SerializeField] private PlayerController p2;
    [SerializeField] private ClapAnimation clapAnimation;
    private PlayerInput p1Input;
    private PlayerInput p2Input;

    [Header("Clap Settings")]
    [SerializeField] private float clapTimeWindow = 0.3f;
    [SerializeField] private float maxClapDistance = 1.6f;
    [SerializeField] private float cooldownDuration = 1f;
    private enum ClapState //FSM
    {
        Ready, //박수 입력 가능
        Waiting, //상대 박수 입력 대기
        Cooldown //쿨타임: 박수 입력 불가
    }

    private ClapState currentState = ClapState.Ready;
    private PlayerInput firstInput;
    private float firstInputTime;
    private float cooldownTimer;
    private bool failedClap;

    [Header("Debug")]
    [Tooltip("혼자 테스트할 때: 이 키 하나로 두 손 박수를 동시에 입력 (빈칸 = 끄기)")]
    [SerializeField] private KeyCode soloTestClapKey = KeyCode.Space;

    [Header("Attack Settings")]
    [SerializeField] private float attackRadius = 0.7f;
    [SerializeField] private int attackDamage = 1;

    private void Awake()
    {
        p1Input = p1.GetComponent<PlayerInput>();
        p2Input = p2.GetComponent<PlayerInput>();
        clapAnimation.Initialize(p1, p2);
    }

    private void OnEnable()
    {
        p1Input.OnClapPressed += HandleP1Clap;
        p2Input.OnClapPressed += HandleP2Clap;
        GameEvents.StateChanged += HandleStateChanged;
    }

    private void OnDisable()
    {
        p1Input.OnClapPressed -= HandleP1Clap;
        p2Input.OnClapPressed -= HandleP2Clap;
        GameEvents.StateChanged -= HandleStateChanged;
        clapAnimation.Cancel();
        firstInput = null;
        currentState = ClapState.Ready;
    }

    // [김유나] 메인에서 Enter(= P2 박수 키)로 시작하면 그 입력이 박수 대기로 남아 시작하자마자 실패 → 화면이 바뀌면 대기 취소
    private void HandleStateChanged(GameState prev, GameState next)
    {
        if (currentState != ClapState.Waiting) return;
        firstInput = null;
        currentState = ClapState.Ready;
    }

    private void LateUpdate()
    {
        if (GameManager.Paused) return;
        // 실패한 박수의 쿨타임 동안에는 가까이 있어도 준비 자세로 돌아가지 않는다.
        bool holdIdle = currentState == ClapState.Cooldown && failedClap;
        clapAnimation.UpdatePrepare(!holdIdle && IsWithinClapDistance(), GetClapCenter());
    }

    private void Update()
    {
        if (GameManager.Paused) return;
        if (DebugFlags.Enabled && soloTestClapKey != KeyCode.None && Input.GetKeyDown(soloTestClapKey))
        {
            HandleP1Clap();
            HandleP2Clap();
        }

        switch (currentState)
        {
            case ClapState.Waiting:
                UpdateWaitingState();
                break;
            case ClapState.Cooldown:
                UpdateCooldownState();
                break;
        }
    }

    // 강화 아이템 반영된 값 (PlayerStats 없으면 인스펙터 값)
    private float TimeWindow => PlayerStats.Instance != null ? PlayerStats.TimingWindow : clapTimeWindow;
    private float MaxDistance => PlayerStats.Instance != null ? PlayerStats.MaxHandDistance : maxClapDistance;
    private float Cooldown => PlayerStats.Instance != null ? PlayerStats.ClapCooldown : cooldownDuration;

    private void UpdateWaitingState()
    {
        //박수 입력 시간 초과 판정
        if (Time.time - firstInputTime <= TimeWindow) return;
        Debug.Log("박수 실패: 입력 시간 초과");
        ClapUtility.Clap(GetClapCenter(), false); // 실패 이벤트 → 콤보 초기화 (한 명만 입력한 경우 포함)
        StartCooldown(failed: true);
    }
    private void UpdateCooldownState()
    {
        cooldownTimer = Mathf.Min(cooldownTimer, Cooldown) - Time.deltaTime; // [김유나] 카페인이 켜지면 진행 중인 쿨타임도 바로 짧아지게
        if (cooldownTimer > 0f) return;

        cooldownTimer = 0f;
        currentState = ClapState.Ready;
        Debug.Log($"{currentState}: 쿨타임 종료");
    }

    private void HandleP1Clap()
    {
        HandleClapInput(p1Input);
    }

    private void HandleP2Clap()
    {
        HandleClapInput(p2Input);
    }
    private void HandleClapInput(PlayerInput player)
    {
        // 스턴(말벌) 중인 손은 박수 불가
        var hand = player.GetComponent<PlayerController>();
        if (hand != null && hand.IsStunned) return;
        if (TempRankingGUI.IsTyping) return; // [김유나] 이름 입력 중엔 박수 안 나감

        switch (currentState)
        {
            case ClapState.Ready:
                if (clapAnimation.IsClapping && !MaxLevelEffects.CaffeineActive) return; // [김유나] 카페인 중엔 박수 애니(0.38초) 끝나기 전에도 다음 박수
                var gm = GameManager.Instance; // [김유나] 시간 초과 뒤·결과 화면에선 박수 안 나감 (남은 벌레는 실패 연출)
                if (gm != null && (gm.IsTimeUp || gm.State == GameState.Result)) return;
                StartWaiting(player);
                break;

            case ClapState.Waiting:
                UpdateWaitingState();
                if (currentState != ClapState.Waiting || player == firstInput) return;
                TryClap();
                break;

            case ClapState.Cooldown:
                Debug.Log("박수 실패: 쿨타임 중 → 쿨타임 초기화");
                ClapUtility.Clap(GetClapCenter(), false); // 실패 이벤트 → 콤보 초기화
                StartCooldown(failed: true); // 기획: 쿨타임 중 한 명이라도 누르면 쿨타임 처음부터
                break;
        }
    }
    private void StartWaiting(PlayerInput player)
    {
        currentState = ClapState.Waiting;

        firstInput = player;
        firstInputTime = Time.time;

        Debug.Log($"{currentState}: {player.gameObject.name} 박수 입력");
    }

    private void StartCooldown(bool failed)
    {
        failedClap = failed;
        currentState = ClapState.Cooldown;
        firstInput = null; //박수 입력 초기화
        cooldownTimer = Cooldown;
        ClapCooldown.StartCooldown(); // UI 쿨타임 게이지용
        Debug.Log($"{currentState}: 쿨타임 시작({cooldownTimer}초)");
    }

    //박수 입력 판정
    private void TryClap()
    {
        if (!IsWithinClapDistance()) //박수 입력 거리 판정
        {
            Debug.Log("박수 실패: 입력 거리 초과");
            ClapUtility.Clap(GetClapCenter(), false); // 실패 이펙트/사운드용 이벤트
            StartCooldown(failed: true);
            return; 
        }

        Clap();
        StartCooldown(failed: false);
    }

    private void Clap()
    {
        if (clapAnimation.IsClapping) clapAnimation.Cancel(); // 카페인 연타: 이전 박수 애니를 끊고 새로 (손이 닿는 0.1초는 쿨타임 0.15초 안에 끝남)
        Vector2 clapCenter = GetClapCenter(); //공격 위치 (Cancel 로 손이 제자리로 돌아온 뒤)
        SfxManager.Play("clap", 1.6f); // [김유나] 두 번째 입력 순간에 바로 박수 소리 (손 닿는 애니 0.1초 뒤 처치 소리가 이어짐)
        clapAnimation.PlayClap(clapCenter, Attack);
    }

    private bool IsWithinClapDistance()
    {
        float distance = Vector2.Distance(p1.PalmPointPosition, p2.PalmPointPosition);
        return distance <= MaxDistance;
    }

    private Vector2 GetClapCenter()
    {
        return (p1.PalmPointPosition + p2.PalmPointPosition) * 0.5f;
    }

    private void Attack(Vector2 center)
    {
        // 반경(PlayerStats.ClapRange) 안 몬스터에 피해 1 + GameEvents.Clapped (아이템 선택/게임 시작/아이템 생성)
        int hits = ClapUtility.Clap(center, true);
        Debug.Log($"짝! 위치: {center}, 맞힌 수: {hits}");
    }

    //디버깅: 시각화 //Codex 사용
    //박수 입력 거리 시각화
    //공격 범위 시각화
    private void OnDrawGizmosSelected() 
    {
        if (p1 == null || p2 == null) return;

        Vector2 center = GetClapCenter();

        //박수 입력 거리
        Gizmos.color = IsWithinClapDistance()
            ? Color.green
            : Color.red;

        Gizmos.DrawLine(
            p1.PalmPointPosition,
            p2.PalmPointPosition
        );

        //박수 중심점
        Gizmos.color = Color.yellow;
        Gizmos.DrawSphere(GetClapCenter(), 0.05f);

        //공격 범위
        Gizmos.color = new Color(0f, 1f, 1f, 0.2f);
        Gizmos.DrawSphere(center, Application.isPlaying ? PlayerStats.ClapRange : attackRadius);
    }
}
