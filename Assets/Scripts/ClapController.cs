using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ClapController : MonoBehaviour
{
    [Header("Players")]
    [SerializeField] private PlayerController p1;
    [SerializeField] private PlayerController p2;
    private PlayerInput p1Input;
    private PlayerInput p2Input;

    [Header("Clap Settings")]
    [SerializeField] private float clapTimeWindow = 0.3f;
    [SerializeField] private float maxClapDistance = 2f;

    [Header("Attack Settings")]
    [SerializeField] private float attackRadius = 2f;
    [SerializeField] private int attackDamage = 1;

    private float p1ClapTime = float.NegativeInfinity;
    private float p2ClapTime = float.NegativeInfinity;

    private void Awake()
    {
        p1Input = p1.GetComponent<PlayerInput>();
        p2Input = p2.GetComponent<PlayerInput>();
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
    }

    private void HandleP1Clap()
    {
        p1ClapTime = Time.time;
        TryClap();
    }

    private void HandleP2Clap()
    {
        p2ClapTime = Time.time;
        TryClap();
    }

    //박수 입력 판정
    private void TryClap()
    {
        float timeDifference = Mathf.Abs(p1ClapTime - p2ClapTime);

        if (timeDifference > clapTimeWindow) return; //박수 입력 시간 판정

        ResetInput();

        if (!IsWithinClapDistance()) //박수 입력 거리 판정
        {
            Debug.Log("박수 실패: 입력 거리 초과");
            return; 
        }

        Clap();
    }

    //박수 입력 초기화(한 번에 박수 여러 번 치는 것 방지)
    private void ResetInput()
    {
        p1ClapTime = float.NegativeInfinity;
        p2ClapTime = float.NegativeInfinity;
    }

    private void Clap()
    {
        Vector2 clapCenter = GetClapCenter(); //공격 위치
        Attack(clapCenter);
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
