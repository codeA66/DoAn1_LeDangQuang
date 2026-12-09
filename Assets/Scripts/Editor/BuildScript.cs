using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace LuHanh.EditorTools
{
    /// <summary>
    /// Build ban Windows ra Builds/Windows/ShadowKnight.exe (cac scene theo Build Profiles, MainMenu dau tien).
    /// Chay tu menu LuHanh -> Build -> Windows, hoac khong mo Unity bang build_windows.bat (batchmode).
    /// </summary>
    public static class BuildScript
    {
        const string OutputDir = "Builds/Windows";
        const string ExeName = "ShadowKnight.exe";

        [MenuItem("LuHanh/Build/Windows")]
        public static void BuildWindows()
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0) { Fail("Build Profiles chua co scene nao."); return; }

            if (Directory.Exists(OutputDir)) Directory.Delete(OutputDir, true);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = Path.Combine(OutputDir, ExeName),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            });

            var s = report.summary;
            if (s.result != BuildResult.Succeeded) { Fail($"Build that bai: {s.result}, {s.totalErrors} loi."); return; }
            // Thu muc go loi Burst ("DoNotShip") khong dua cho nguoi choi.
            foreach (var dir in Directory.GetDirectories(OutputDir, "*_DoNotShip")) Directory.Delete(dir, true);
            Debug.Log($"[BuildScript] Build xong: {Path.GetFullPath(OutputDir)} ({s.totalSize / (1024 * 1024)} MB, {s.totalTime.TotalSeconds:F0} s).");
        }

        static void Fail(string message)
        {
            Debug.LogError("[BuildScript] " + message);
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }
    }
}
