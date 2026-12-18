using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ClapController : MonoBehaviour
{
    [Header("Players")]
    [SerializeField] private PlayerInput p1;
    [SerializeField] private PlayerInput p2;

    [Header("Clap Settings")]
    [SerializeField] private float clapTimeWindow = 0.3f;

    private float p1ClapTime = float.NegativeInfinity;
    private float p2ClapTime = float.NegativeInfinity;

    private void OnEnable()
    {
        p1.OnClapPressed += HandleP1Clap;
        p2.OnClapPressed += HandleP2Clap;
    }

    private void OnDisable()
    {
        p1.OnClapPressed -= HandleP1Clap;
        p2.OnClapPressed -= HandleP2Clap;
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

        if (timeDifference > clapTimeWindow) return;

        ResetInput();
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
        Debug.Log("짝!");
    }
}
