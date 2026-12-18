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
        Debug.Log($"짝! 위치: {clapCenter}");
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

    private void OnDrawGizmosSelected() //디버그: 박수 입력 거리 시각화 //Codex 사용
    {
        if (p1 == null || p2 == null) return;

        Gizmos.color = IsWithinClapDistance()
            ? Color.green
            : Color.red;

        Gizmos.DrawLine(
            p1.PalmPointPosition,
            p2.PalmPointPosition
        );

        Gizmos.color = Color.yellow;
        Gizmos.DrawSphere(GetClapCenter(), 0.05f);
    }
}
