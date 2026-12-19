using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

/// 기획(피그마) UI 폰트 "카페24 써라운드"를 TMP 기본 폰트로. 웹 빌드에서 한글이 안 보이는 문제 해결용.
public static class SescoFont
{
    const string FontPath = "Assets/Fonts/Cafe24Ssurround-v2.0.ttf";
    const string AssetPath = "Assets/Fonts/Cafe24Ssurround SDF.asset";
    const string FallbackPath = "Assets/Fonts/Upgrade Korean SDF.asset"; // 노토 산스 KR: 카페24에 없는 글자 대비

    [MenuItem("Sesco/5. 한글 폰트 세팅 (카페24 써라운드)")]
    public static void Setup()
    {
        var font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
        if (font == null) { Debug.LogError("폰트 파일 없음: " + FontPath); return; }

        var fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetPath);
        if (fa == null)
        {
            // Dynamic: 쓰는 글자만 실행 중에 아틀라스에 그림 (한글 1만 자를 미리 굽지 않음)
            fa = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, true);
            fa.name = "Cafe24Ssurround SDF";
            AssetDatabase.CreateAsset(fa, AssetPath);
            fa.material.name = fa.name + " Material";
            fa.atlasTextures[0].name = fa.name + " Atlas";
            AssetDatabase.AddObjectToAsset(fa.material, fa);
            AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
        }

        // 카페24 써라운드는 원래 굵은 글꼴이라 TMP 가짜 볼드(글자 사이 +7, 획 두께)를 끔. 안 끄면 Bold 글자들이 옆으로 늘어나 보임
        fa.boldStyle = 0f;
        fa.boldSpacing = 0f;
        fa.material.SetFloat(ShaderUtilities.ID_WeightBold, fa.material.GetFloat(ShaderUtilities.ID_WeightNormal));

        var fallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FallbackPath);
        if (fallback != null)
        {
            fa.fallbackFontAssetTable ??= new List<TMP_FontAsset>();
            if (!fa.fallbackFontAssetTable.Contains(fallback)) fa.fallbackFontAssetTable.Add(fallback);
        }
        EditorUtility.SetDirty(fa);

        // TMP 기본 폰트 교체 (새로 만드는 TMP 글자, 런타임 생성 글자 모두 이걸 씀)
        var settings = TMP_Settings.instance;
        var so = new SerializedObject(settings);
        so.FindProperty("m_defaultFontAsset").objectReferenceValue = fa;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(settings);

        // 열린 씬에서 영문 기본 폰트(LiberationSans)와 노토(강화 카드)를 쓰던 글자를 카페24로
        int changed = 0;
        foreach (var t in Object.FindObjectsOfType<TMP_Text>(true))
        {
            if (t.font == null || t.font == fa || !(t.font.name.StartsWith("LiberationSans") || t.font == fallback)) continue; // 강화 카드(노토)도 피그마대로 카페24
            var oldMat = t.fontSharedMaterial;
            bool customMat = oldMat != null && oldMat != t.font.material;
            Undo.RecordObject(t, "Korean font");
            t.font = fa;
            t.fontSharedMaterial = customMat ? Cafe24Copy(oldMat, fa) : fa.material;
            EditorUtility.SetDirty(t);
            changed++;
        }
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();
        Debug.Log($"[Sesco] 카페24 써라운드 폰트 세팅 끝: 기본 폰트 교체, 씬 글자 {changed}개 변경");
    }

    // 팀원이 만든 글자 머티리얼(외곽선 등)은 색·외곽선을 살려서 카페24 아틀라스용 복사본으로
    static Material Cafe24Copy(Material src, TMP_FontAsset fa)
    {
        string path = "Assets/Fonts/Cafe24 " + src.name.Replace(" (Instance)", "") + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null) return mat;
        mat = new Material(src);
        mat.SetTexture(ShaderUtilities.ID_MainTex, fa.atlasTexture);
        mat.SetFloat(ShaderUtilities.ID_TextureWidth, fa.atlasWidth);
        mat.SetFloat(ShaderUtilities.ID_TextureHeight, fa.atlasHeight);
        mat.SetFloat(ShaderUtilities.ID_GradientScale, fa.atlasPadding + 1);
        // 카페24는 이미 굵어서 노토용 굵게(FaceDilate)를 그대로 쓰면 뭉개짐
        mat.SetFloat(ShaderUtilities.ID_FaceDilate, Mathf.Min(mat.GetFloat(ShaderUtilities.ID_FaceDilate), 0.1f));
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }
}
