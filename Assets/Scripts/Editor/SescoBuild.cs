#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Sesco → 3. 일반판 (Builds/WebGL_Release): 디버그 키·HUD 끔, 온라인 랭킹 저장 켬 (SESCO_NO_DEBUG)
/// Sesco → 4. 디버그판 (Builds/WebGL_Debug): 디버그 키·HUD 켬, 온라인 랭킹 저장 끔
/// itch.io 업로드용 설정(압축 끔 = 어느 서버에서도 실행됨).
/// 결과 폴더 안의 파일들(index.html, Build, TemplateData)을 바로 zip 하면 됨 (폴더째 X).
/// </summary>
public static class SescoBuild
{
    // 시작 화면 → 이름 입력 → 게임 순서 (첫 씬이 시작 씬)
    static readonly string[] ScenePaths =
    {
        "Assets/Scenes/MainMenu.unity",
        "Assets/Scenes/NameInputScene.unity",
        "Assets/Scenes/GameScene.unity",
    };

    [MenuItem("Sesco/3. WebGL 빌드 - 일반판 (디버그 끔, 온라인 랭킹 저장)")]
    public static void BuildWebGL() => Build("Builds/WebGL_Release", true);

    [MenuItem("Sesco/4. WebGL 빌드 - 디버그판 (디버그 켬, 온라인 랭킹 저장 안 함)")]
    public static void BuildWebGLDebug() => Build("Builds/WebGL_Debug", false);

    static void Build(string OutputDir, bool noDebug)
    {
        var missing = ScenePaths.Where(p => !File.Exists(p)).ToArray();
        if (missing.Length > 0)
        {
            EditorUtility.DisplayDialog("WebGL 빌드", string.Join("\n", missing) + " 가 없어요.", "확인");
            return;
        }

        // 빌드 씬: 위 순서를 맨 앞에
        var scenes = ScenePaths.Select(p => new EditorBuildSettingsScene(p, true)).ToList();
        scenes.AddRange(EditorBuildSettings.scenes.Where(s => !ScenePaths.Contains(s.path)));
        EditorBuildSettings.scenes = scenes.ToArray();

        // itch.io 호환: 압축 끔 (서버 헤더 설정 없이 실행)
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
        PlayerSettings.WebGL.decompressionFallback = false;
        PlayerSettings.WebGL.dataCaching = true;
        PlayerSettings.defaultWebScreenWidth = 1280;   // itch.io 임베드 크기 (16:9). 전체화면 버튼으로 키울 수 있음
        PlayerSettings.defaultWebScreenHeight = 720;
        PlayerSettings.productName = "불청객에게 박수를!";
        PlayerSettings.companyName = "세스코 지망생";

        // 에디터 플랫폼도 WebGL 로 (File > Build And Run 이 Windows 로 빌드되지 않게)
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);
        EditorUserBuildSettings.SetBuildLocation(BuildTarget.WebGL, OutputDir);

        // 이전 빌드 결과 정리 (다른 플랫폼 파일이 섞이지 않게)
        if (Directory.Exists(OutputDir) && !FileUtil.DeleteFileOrDirectory(OutputDir))
            Debug.LogWarning($"[Sesco] {OutputDir} 를 지우지 못했어요. 열려 있는 파일이 있는지 확인하세요.");

        var options = new BuildPlayerOptions
        {
            scenes = ScenePaths,
            locationPathName = OutputDir,
            target = BuildTarget.WebGL,
            options = BuildOptions.None,
            extraScriptingDefines = noDebug ? new[] { "SESCO_NO_DEBUG" } : null,
        };

        var report = BuildPipeline.BuildPlayer(options);
        var s = report.summary;
        if (s.result == BuildResult.Succeeded)
        {
            Debug.Log($"[Sesco] WebGL 빌드 성공: {Path.GetFullPath(OutputDir)} ({s.totalSize / (1024 * 1024)} MB, {s.totalTime.TotalSeconds:0}초)");
            EditorUtility.RevealInFinder(Path.Combine(OutputDir, "index.html"));
        }
        else
        {
            Debug.LogError($"[Sesco] WebGL 빌드 실패: {s.result}, 에러 {s.totalErrors}개");
        }
    }
}
#endif
