using UnityEngine;

/// <summary>
/// [김유나] 말벌 돌진 경로 화살표. 공격 예고 때 Show, 돌진 끝나면 Hide.
/// 프리팹에 안 붙여도 됨: 말벌이 처음 공격할 때 자식 오브젝트로 자동 생성.
/// </summary>
public class DashArrow : MonoBehaviour
{
    static Material sharedMaterial;

    LineRenderer shaft;
    LineRenderer head;

    public static DashArrow Create(Transform owner, Color color, float width)
    {
        var go = new GameObject("DashArrow");
        go.transform.SetParent(owner, false);
        var arrow = go.AddComponent<DashArrow>();
        arrow.shaft = arrow.MakeLine("Shaft", 2, color, width);
        arrow.head = arrow.MakeLine("Head", 3, color, width);
        arrow.Hide();
        return arrow;
    }

    LineRenderer MakeLine(string objectName, int points, Color color, float width)
    {
        var go = new GameObject(objectName);
        go.transform.SetParent(transform, false);
        var lr = go.AddComponent<LineRenderer>();
        lr.useWorldSpace = true;
        lr.positionCount = points;
        lr.startWidth = lr.endWidth = width;
        lr.startColor = lr.endColor = color;
        lr.numCapVertices = 2;
        lr.numCornerVertices = 2;
        lr.sortingOrder = 5;
        lr.sharedMaterial = LineMaterial;
        return lr;
    }

    static Material LineMaterial
    {
        get
        {
            if (sharedMaterial != null) return sharedMaterial;
            var shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            sharedMaterial = new Material(shader);
            return sharedMaterial;
        }
    }

    /// from 에서 direction 방향으로 length 만큼 화살표
    public void Show(Vector2 from, Vector2 direction, float length)
    {
        direction = direction.normalized;
        Vector2 tip = from + direction * length;
        float headSize = Mathf.Min(0.4f, length * 0.3f);
        Vector2 back = tip - direction * headSize;
        Vector2 side = new Vector2(-direction.y, direction.x) * headSize * 0.6f;

        shaft.SetPosition(0, from);
        shaft.SetPosition(1, back);
        head.SetPosition(0, back + side);
        head.SetPosition(1, tip);
        head.SetPosition(2, back - side);
        gameObject.SetActive(true);
    }

    public void Hide() => gameObject.SetActive(false);
}
