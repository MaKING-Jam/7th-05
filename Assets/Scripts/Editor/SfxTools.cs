using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

/// 효과음 정리 (김유나): Resources/Sfx/Pick 의 모든 소리를 2초 이내로 자르고 음량을 맞춰 16bit 모노 wav 로 다시 저장.
/// 원본은 C:\Temp\sfx_backup 에 복사해 둠. 다시 돌려도 됨 (이미 정리된 파일은 길이·음량만 다시 맞춤).
public static class SfxTools
{
    const string Folder = "Assets/Resources/Sfx/Pick";
    const string Backup = @"C:\Temp\sfx_backup";
    const float MaxLen = 2f, Fade = 0.1f, TargetRmsDb = -18f, Ceiling = 0.89f;

    // 기본 대비 dB. 표에 없으면 0 (보통)
    static readonly Dictionary<string, float> Gain = new Dictionary<string, float>
    {
        // 작게: 자주 나거나 배경 같은 소리
        { "monster_spawn", -9 }, { "timer_tick", -9 }, { "combo_up", -9 }, { "button", -9 }, { "item_use", -9 },
        { "trap_catch", -9 }, { "web_stick", -9 }, { "stat_max", -9 }, { "restart", -9 },
        // 조금 작게
        { "kill", -4 }, { "multi_kill_2", -4 }, { "multi_kill_3", -4 }, { "multi_kill_4", -4 }, { "multi_kill_5", -4 },
        { "clap_fail", -4 }, { "cockroach_flee", -4 },
        // 조금 크게 (최대 크기 제한은 같음)
        { "giant_clap", 2 }, { "laser", 2 }, { "explosion", 2 }, { "bomb_explode", 2 }, { "boss_appear", 2 },
        { "boss_kill", 2 }, { "dash", 2 }, { "caffeine", 2 },
    };

    [MenuItem("Sesco/6. 효과음 정리 (2초 이내, 음량 맞춤)")]
    static void Run()
    {
        Directory.CreateDirectory(Backup);
        var log = new StringBuilder("[Sfx 정리] 이름 | 길이 전→후 | RMS dB 전→후\n");
        foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { Folder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            string name = Path.GetFileNameWithoutExtension(path);
            string baseName = System.Text.RegularExpressions.Regex.Replace(name, "_v\\d+$", "");
            float[] mono = ReadMono(clip);
            int rate = clip.frequency; // 아래에서 원본을 지우면 clip 을 못 씀
            float[] outS = Process(mono, rate, Gain.TryGetValue(baseName, out var g) ? g : 0f);

            string full = Path.GetFullPath(path);
            string bak = Path.Combine(Backup, Path.GetFileName(path));
            if (!File.Exists(bak)) File.Copy(full, bak);
            string wavPath = Folder + "/" + name + ".wav";
            if (path != wavPath) AssetDatabase.DeleteAsset(path);
            File.WriteAllBytes(Path.GetFullPath(wavPath), Wav(outS, rate));
            log.AppendLine($"{name} | {mono.Length / (float)rate:0.00}s→{outS.Length / (float)rate:0.00}s | {Db(Rms(mono)):0}→{Db(Rms(outS)):0}");
        }
        AssetDatabase.Refresh();
        // Unity 기본 normalize 가 음량을 다시 최대로 올리지 않게 끔
        foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { Folder }))
        {
            var imp = (AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
            var so = new SerializedObject(imp);
            var n = so.FindProperty("m_Normalize") ?? so.FindProperty("normalize");
            if (n == null || !n.boolValue) continue;
            n.boolValue = false; so.ApplyModifiedProperties(); imp.SaveAndReimport();
        }
        Debug.Log(log.ToString());
    }

    static float[] ReadMono(AudioClip clip)
    {
        var all = new float[clip.samples * clip.channels];
        clip.GetData(all, 0);
        var m = new float[clip.samples];
        for (int i = 0; i < m.Length; i++)
        {
            float s = 0; for (int c = 0; c < clip.channels; c++) s += all[i * clip.channels + c];
            m[i] = s / clip.channels;
        }
        return m;
    }

    static float[] Process(float[] x, int rate, float gainDb)
    {
        float peak = 0; foreach (var v in x) peak = Mathf.Max(peak, Mathf.Abs(v));
        if (peak <= 0) return x;
        int start = 0; while (start < x.Length && Mathf.Abs(x[start]) < peak * 0.02f) start++;
        start = Mathf.Max(0, start - rate / 200); // 시작 5ms 남김
        int end = x.Length; while (end > start && Mathf.Abs(x[end - 1]) < peak * 0.005f) end--;
        int len = Mathf.Min(end - start, (int)(MaxLen * rate));
        var y = new float[len];
        System.Array.Copy(x, start, y, 0, len);
        int fade = Mathf.Min(len, (int)(Fade * rate));
        for (int i = 0; i < fade; i++) y[len - 1 - i] *= i / (float)fade;
        float k = Mathf.Pow(10, (TargetRmsDb + gainDb) / 20f) / Mathf.Max(Rms(y), 1e-6f);
        float p2 = 0; foreach (var v in y) p2 = Mathf.Max(p2, Mathf.Abs(v));
        k = Mathf.Min(k, Ceiling * Mathf.Pow(10, Mathf.Min(gainDb, 0) / 20f) / p2); // 작게 할 소리는 최대 크기도 같이 낮춤
        for (int i = 0; i < len; i++) y[i] *= k;
        if (len < rate * 0.07f) System.Array.Resize(ref y, (int)(rate * 0.07f)); // WebGL(AAC)는 2049 샘플보다 짧은 소리를 못 읽음
        return y;
    }

    // 소리 나는 부분만 RMS (짧은 소리가 무음 때문에 작게 계산되지 않게)
    static float Rms(float[] y)
    {
        float peak = 0; foreach (var v in y) peak = Mathf.Max(peak, Mathf.Abs(v));
        double sum = 0; int n = 0;
        foreach (var v in y) if (Mathf.Abs(v) > peak * 0.05f) { sum += v * v; n++; }
        return n == 0 ? 0 : Mathf.Sqrt((float)(sum / n));
    }

    static float Db(float v) => 20 * Mathf.Log10(Mathf.Max(v, 1e-6f));

    static byte[] Wav(float[] s, int rate)
    {
        using var ms = new MemoryStream();
        using var w = new BinaryWriter(ms);
        int bytes = s.Length * 2;
        w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + bytes); w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
        w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16);
        w.Write(Encoding.ASCII.GetBytes("data")); w.Write(bytes);
        foreach (var v in s) w.Write((short)Mathf.Clamp(Mathf.RoundToInt(v * 32767f), -32768, 32767));
        return ms.ToArray();
    }
}
