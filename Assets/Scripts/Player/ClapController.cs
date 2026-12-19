using UnityEngine;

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
    [SerializeField] private float maxClapDistance = 2f;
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

    [Header("Attack Settings")]
    [SerializeField] private float attackRadius = 2f;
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
    }

    private void OnDisable()
    {
        p1Input.OnClapPressed -= HandleP1Clap;
        p2Input.OnClapPressed -= HandleP2Clap;
        clapAnimation.Cancel();
        firstInput = null;
        currentState = ClapState.Ready;
    }

    private void LateUpdate()
    {
        // 실패한 박수의 쿨타임 동안에는 가까이 있어도 준비 자세로 돌아가지 않는다.
        bool holdIdle = currentState == ClapState.Cooldown && failedClap;
        clapAnimation.UpdatePrepare(!holdIdle && IsWithinClapDistance());
    }

    private void Update()
    {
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

    private void UpdateWaitingState()
    {
        //박수 입력 시간 초과 판정
        if (Time.time - firstInputTime <= clapTimeWindow) return;
        Debug.Log("박수 실패: 입력 시간 초과");
        StartCooldown(failed: true);
    }
    private void UpdateCooldownState()
    {
        cooldownTimer -= Time.deltaTime;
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
        switch (currentState)
        {
            case ClapState.Ready:
                if (clapAnimation.IsClapping) return;
                StartWaiting(player);
                break;

            case ClapState.Waiting:
                UpdateWaitingState();
                if (currentState != ClapState.Waiting || player == firstInput) return;
                TryClap();
                break;

            case ClapState.Cooldown:
                StartCooldown(failed: true);
                Debug.Log("박수 실패: 쿨타임 중");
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
        cooldownTimer = cooldownDuration;
        Debug.Log($"{currentState}: 쿨타임 시작({cooldownDuration}초)");
    }

    //박수 입력 판정
    private void TryClap()
    {
        if (!IsWithinClapDistance()) //박수 입력 거리 판정
        {
            Debug.Log("박수 실패: 입력 거리 초과");
            StartCooldown(failed: true);
            return; 
        }

        Clap();
        StartCooldown(failed: false);
    }

    private void Clap()
    {
        Vector2 clapCenter = GetClapCenter(); //공격 위치
        clapAnimation.PlayClap(clapCenter, Attack);
    }

    private bool IsWithinClapDistance()
    {
        float distance = Vector2.Distance(p1.PalmPointPosition, p2.PalmPointPosition);
        return distance <= maxClapDistance;
    }

    private Vector2 GetClapCenter()
    {
        return (p1.PalmPointPosition + p2.PalmPointPosition) * 0.5f;
    }

    private void Attack(Vector2 center)
    {
        Debug.Log($"짝! 위치: {center}");
        //TODO: 공격 범위 내 몬스터 탐색
        //TODO: 탐색된 몬스터에 피해 전달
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
        Gizmos.DrawSphere(center, attackRadius);
    }
}
