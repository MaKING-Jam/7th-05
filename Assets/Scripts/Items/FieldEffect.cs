using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 트랩/거미줄/폭탄 공통. 비주얼 프리팹이 없으면 원 테두리를 그려줌.
/// 게임 상태가 InGame 이 아니게 되면 스스로 사라짐.
/// </summary>
public abstract class FieldEffect : MonoBehaviour
{
    protected static readonly Collider2D[] buffer = new Collider2D[64];

    protected virtual void OnEnable() => GameEvents.StateChanged += HandleState;
    protected virtual void OnDisable() => GameEvents.StateChanged -= HandleState;

    void HandleState(GameState prev, GameState next)
    {
        if (next != GameState.InGame) Destroy(gameObject);
    }

    /// 반경 안의 몬스터(IDamageable) 오브젝트 목록. centerOnly 면 몸 중심이 반경 안인 것만 (기본: 몸 가장자리만 닿아도)
    protected List<GameObject> MonstersInRadius(float radius, bool centerOnly = false)
    {
        var result = new List<GameObject>();
        int n = Physics2D.OverlapCircleNonAlloc(transform.position, radius, buffer);
        for (int i = 0; i < n; i++)
        {
            var d = buffer[i].GetComponentInParent<IDamageable>() as Component;
            if (d == null || result.Contains(d.gameObject)) continue;
            if (centerOnly && Vector2.Distance(d.transform.position, transform.position) > radius) continue;
            result.Add(d.gameObject);
        }
        return result;
    }

    public void DrawCircle(float radius, int segments = 48)
    {
        var lr = gameObject.AddComponent<LineRenderer>();
        lr.useWorldSpace = false;
        lr.loop = true;
        lr.positionCount = segments;
        lr.startWidth = lr.endWidth = 0.05f;
        var shader = Shader.Find("Sprites/Default");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (shader != null) lr.material = new Material(shader);
        lr.startColor = lr.endColor = CircleColor;
        lr.sortingOrder = -1; // [김유나] 벌레보다 아래
        for (int i = 0; i < segments; i++)
        {
            float a = i * Mathf.PI * 2f / segments;
            lr.SetPosition(i, new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0f));
        }
    }

    protected virtual Color CircleColor => Color.white;
}

/// 범위 안 몬스터의 이동을 멈추고 관리 (트랩/거미줄)
public abstract class LockingFieldEffect : FieldEffect
{
    protected readonly HashSet<MonsterStatus> locked = new HashSet<MonsterStatus>();

    protected void LockInRadius(float radius, bool centerOnly = false)
    {
        foreach (var m in MonstersInRadius(radius, centerOnly))
        {
            var s = MonsterStatus.GetOrAdd(m);
            if (locked.Add(s)) s.Lock();
        }
    }

    protected virtual void OnDestroy()
    {
        foreach (var s in locked) if (s != null) s.Unlock();
        locked.Clear();
    }
}
