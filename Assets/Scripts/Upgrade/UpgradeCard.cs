using TMPro;
using UnityEngine;

/// <summary>
/// 월드에 놓이는 강화 카드. Collider2D 필수 (박수 위치 판정용).
/// 텍스트/아이콘은 비워도 동작함. 꾸미기는 그래픽/UI 담당이 프리팹에서.
/// </summary>
public class UpgradeCard : MonoBehaviour
{
    [SerializeField] SpriteRenderer iconRenderer;
    [SerializeField] TMP_Text nameText;
    [SerializeField] TMP_Text descriptionText;
    [SerializeField] TMP_Text stackText;

    public int Index { get; private set; }
    public UpgradeData Data { get; private set; }

    public void Setup(int index, UpgradeData data, int currentStacks)
    {
        Index = index;
        Data = data;
        if (iconRenderer != null && data.icon != null) iconRenderer.sprite = data.icon;
        if (nameText != null) nameText.text = data.displayName;
        if (descriptionText != null) descriptionText.text = data.description;
        if (stackText != null) stackText.text = data.kind == UpgradeKind.Stat ? $"{currentStacks}/{data.maxStacks}" : "";
    }
}
