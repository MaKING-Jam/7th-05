using UnityEngine;

public class ComboManager : MonoBehaviour
{
    public int CurrentCombo { get; private set; } = 0;

    // 현재 콤보에 따른 점수 배율
    public float CurrentMultiplier
    {
        get
        {
            if (CurrentCombo <= 0)
                return 1.0f;

            return Mathf.Min(
                1.0f + (CurrentCombo - 1) * 0.2f,
                2.0f
            );
        }
    }

    // 공격 성공 시 콤보 증가
    public void IncreaseCombo()
    {
        CurrentCombo++;

        Debug.Log(
            $"현재 콤보: {CurrentCombo}, 점수 배율: {CurrentMultiplier}"
        );
    }

    // 공격 실패 시 콤보 초기화
    public void ResetCombo()
    {
        CurrentCombo = 0;

        Debug.Log("콤보 초기화!");
    }
}