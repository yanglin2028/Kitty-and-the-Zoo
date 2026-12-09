// ---------------------------------------------------------------------------
//  EditorBuild.cs  (Editor only)
//
//  Command-line / menu driven player builds.
//  Windows : Build/Windows/Kitty and the Zoo.exe
//  Android : Build/Android/Kitty and the Zoo.apk   (ARMv7 + ARM64)
//
//  Batch usage:
//    Unity.exe -quit -batchmode -projectPath <proj> -executeMethod KittyZoo.EditorBuild.BuildWindows
//    Unity.exe -quit -batchmode -projectPath <proj> -buildTarget Android -executeMethod KittyZoo.EditorBuild.BuildAndroid
// ---------------------------------------------------------------------------
#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace KittyZoo
{
    public static class EditorBuild
    {
        public const string ProductName = "Kitty and the Zoo";
        const string WinDir = "Build/Windows";
        const string AndroidDir = "Build/Android";

        [MenuItem("KittyZoo/打包 Windows (exe)", false, 40)]
        public static void BuildWindowsFromMenu()
        {
            BuildWindows();
        }

        [MenuItem("KittyZoo/打包 Android (apk)", false, 41)]
        public static void BuildAndroidFromMenu()
        {
            BuildAndroid();
        }

        public static void BuildWindows()
        {
            PlayerSettings.productName = ProductName;
            Run(BuildTarget.StandaloneWindows64, Path.Combine(WinDir, ProductName + ".exe"));
        }

        public static void BuildAndroid()
        {
            PlayerSettings.productName = ProductName;
            // 32 + 64 位都打进同一个 apk，老机器和纯 64 位新机器都能装
            PlayerSettings.Android.targetArchitectures =
                AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
            // 明确要 apk 而不是 aab
            EditorUserBuildSettings.buildAppBundle = false;

            Run(BuildTarget.Android, Path.Combine(AndroidDir, ProductName + ".apk"));
        }

        static void Run(BuildTarget target, string outPath)
        {
            string dir = Path.GetDirectoryName(outPath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            string[] scenes = EditorBuildSettings.scenes
                .Where(s => s.enabled)
                .Select(s => s.path)
                .ToArray();

            if (scenes.Length == 0)
            {
                Debug.LogError("[EditorBuild] 构建列表里没有启用的场景，已中止。");
                Exit(1);
                return;
            }

            Debug.Log("[EditorBuild] 目标=" + target + "  输出=" + outPath);
            Debug.Log("[EditorBuild] 场景=" + string.Join(", ", scenes));

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outPath,
                target = target,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary s = report.summary;

            Debug.Log(string.Format(
                "[EditorBuild] 结果={0} 大小={1:F1}MB 耗时={2} 错误={3}",
                s.result, s.totalSize / 1024f / 1024f, s.totalTime, s.totalErrors));

            if (s.result != BuildResult.Succeeded)
            {
                Debug.LogError("[EditorBuild] 打包失败：" + s.result);
                Exit(1);
                return;
            }

            Exit(0);
        }

        /// <summary>批处理模式下用退出码把成功/失败传给调用方；交互模式什么都不做。</summary>
        static void Exit(int code)
        {
            if (Application.isBatchMode) EditorApplication.Exit(code);
        }
    }
}
#endif
