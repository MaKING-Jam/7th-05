using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(MonsterSpriteAnimation)), CanEditMultipleObjects]
public sealed class MonsterSpriteAnimationEditor : Editor
{
    static readonly string[] Modes = { "프레임 1", "프레임 2", "자동 재생" };
    int mode = 2;

    public override bool RequiresConstantRepaint() => mode == 2 && targets.Length == 1;

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        if (targets.Length != 1) return;

        var animation = (MonsterSpriteAnimation)target;
        var first = animation.frame1;
        var second = animation.frame2;
        if (!first.sprite) return;
        if (!second.sprite || first.sprite == second.sprite)
            EditorGUILayout.HelpBox("두 번째 그림이 준비되면 Frame 2의 Sprite에 넣어 주세요.", MessageType.Info);

        EditorGUILayout.Space();
        mode = GUILayout.Toolbar(mode, Modes);
        bool showSecond = mode == 1 || (mode == 2 &&
            EditorApplication.timeSinceStartup / Mathf.Max(0.01f, animation.frameInterval) % 2 >= 1);
        var frame = showSecond && second.sprite ? second : first;

        // 두 장 모두 같은 중심과 배율로 표시해야 위치 차이와 크기 변화가 보인다.
        Rect area = GUILayoutUtility.GetRect(1, 180, GUILayout.ExpandWidth(true));
        if (Event.current.type != EventType.Repaint) return;
        EditorGUI.DrawRect(area, new Color(0.34f, 0.37f, 0.41f));
        var guide = new Color(1f, 1f, 1f, 0.2f);
        EditorGUI.DrawRect(new Rect(area.center.x, area.y, 1, area.height), guide);
        EditorGUI.DrawRect(new Rect(area.x, area.center.y, area.width, 1), guide);
        Vector2 reference = first.sprite.rect.size / first.sprite.pixelsPerUnit;
        float zoom = 0.76f * Mathf.Min(area.width / reference.x, area.height / reference.y);
        Sprite sprite = frame.sprite;
        float pixels = zoom / sprite.pixelsPerUnit;
        Vector2 size = Vector2.Scale(sprite.rect.size, frame.scale) * pixels;
        Vector2 offset = Vector2.Scale(frame.offsetPixels, new Vector2(1, -1)) * pixels;
        GUI.BeginGroup(area);
        GUI.DrawTexture(new Rect((area.size - size) * 0.5f + offset, size), sprite.texture);
        GUI.EndGroup();
    }
}
