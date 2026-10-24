using System;
using System.IO;
using System.IO.Compression;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TiantaiDash.EditorTools
{
    /// <summary>
    /// 一键出 Windows Demo（测试版）。
    ///
    /// 为什么要脚本化：手动 File → Build 每次要记得改产品名/版本/全屏/过场场景，
    /// 漏一项就会出一个"名字叫 dash、默认独占全屏、还带着空场景"的包，
    /// 测试者拿到第一天就会踩坑。这里把「设置 + 场景列表 + 打包 + 压缩」固化成一条命令。
    ///
    /// 用法：
    /// - 菜单：Tools/天台疾行/⑤ 构建 Windows Demo
    /// - 命令行（CI 用）：
    ///   Unity.exe -quit -batchmode -projectPath . ^
    ///     -executeMethod TiantaiDash.EditorTools.BuildDemo.BuildWindowsDemo
    ///
    /// 产物：Build/TiantaiDash_v0.9.0/TiantaiDash.exe（以及同名 zip）
    /// </summary>
    public static class BuildDemo
    {
        // ================== 出包参数：改这里 ==================
        const string GameScene = "Assets/_Project/Scenes/Level_01.unity";
        public const string ProductName = "Tiantai Dash";   // 英文名，进 itch.io/抖音；中文名留给标题界面
        public const string CompanyName = "TiantaiDash";    // 决定存档路径 %LOCALAPPDATA%Low\TiantaiDash
        public static string Version = "0.9.0";             // 测试版号，会显示在 HUD 右上角

        const string OutputRoot = "Build";

        // ================== 菜单 ==================

        [MenuItem("Tools/天台疾行/⑤ 构建 Windows Demo", false, 30)]
        public static void BuildWindowsDemoFromMenu()
        {
            BuildWindowsDemo();
            EditorUtility.DisplayDialog("构建完成",
                "产物：\n" + ProjectPath(LastBuildFolder()), "好");
        }

        static string _lastFolder;

        // ================== 主流程 ==================

        public static void BuildWindowsDemo()
        {
            if (Application.isPlaying)
                throw new InvalidOperationException("请先退出 Play 模式再构建。");

            ApplyPlayerSettings();
            ApplyBuildScenes();

            // 场景有未保存改动时，BuildPlayer 取的是磁盘版本，这里先落盘
            if (!Application.isBatchMode)
            {
                EditorSceneManager.SaveOpenScenes();
            }

            string folder = Path.Combine(OutputRoot, "TiantaiDash_v" + Version);
            Directory.CreateDirectory(folder);
            _lastFolder = folder;

            string exePath = Path.GetFullPath(Path.Combine(folder, ProductName + ".exe"));

            var options = new BuildPlayerOptions
            {
                scenes = new[] { GameScene },
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None,
            };

            DateTime started = DateTime.Now;
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            string info = string.Format(
                "{0} v{1}\nbuilt: {2:yyyy-MM-dd HH:mm}\nresult: {3}\nerrors: {4}  warnings: {5}\nsize: {6:F1} MB\ntime: {7:F1}s\nunity: {8}\n",
                ProductName, Version, started, summary.result,
                summary.totalErrors, summary.totalWarnings,
                summary.totalSize / (1024f * 1024f),
                (DateTime.Now - started).TotalSeconds,
                Application.unityVersion);

            File.WriteAllText(Path.Combine(folder, "build_info.txt"), info);
            Debug.Log("[BuildDemo] " + info.Replace("\n", " | "));

            if (summary.result != BuildResult.Succeeded)
                throw new Exception("构建失败：" + summary.result + "，详见 Console / build_info.txt");

            string zip = ZipFolder(folder);
            Debug.Log("[BuildDemo] 完成：" + Path.GetFullPath(zip));
        }

        // ================== 设置 ==================

        /// <summary>把 Player 设置调成"测试者友好"的状态。全部幂等，每次出包都会覆盖。</summary>
        public static void ApplyPlayerSettings()
        {
            PlayerSettings.productName = ProductName;
            PlayerSettings.companyName = CompanyName;
            PlayerSettings.bundleVersion = Version;

            // 测试版一律窗口化：独占全屏在双屏 / 小屏 / 录屏时会让人一脸问号
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.defaultIsNativeResolution = false;
            PlayerSettings.resizableWindow = true;

            // 切出去截图 / 回消息时游戏不能停表（编辑器里踩过这个坑）
            PlayerSettings.runInBackground = true;
            PlayerSettings.visibleInBackground = true;

            AssetDatabase.SaveAssets();
        }

        /// <summary>Build Settings 里只留正式关卡：SampleScene 一旦被误入就是空场景。</summary>
        public static void ApplyBuildScenes()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(GameScene, true),
            };
        }

        // ================== 压缩 ==================

        static string ZipFolder(string folder)
        {
            string zipPath = Path.GetFullPath(folder.TrimEnd('/', '\\') + "_win64.zip");
            try
            {
                if (File.Exists(zipPath)) File.Delete(zipPath);
                ZipFile.CreateFromDirectory(Path.GetFullPath(folder), zipPath,
                    System.IO.Compression.CompressionLevel.Optimal, false);
                Debug.Log("[BuildDemo] zip: " + zipPath + " (" +
                          (new FileInfo(zipPath).Length / (1024f * 1024f)).ToString("F1") + " MB)");
            }
            catch (Exception e)
            {
                // 压缩失败不该让构建算失败：exe 已经出来了，手动压也一样
                Debug.LogWarning("[BuildDemo] zip 失败（exe 已生成，可手动压缩）：" + e.Message);
                return "";
            }
            return zipPath;
        }

        static string LastBuildFolder() => _lastFolder ?? Path.Combine(OutputRoot, "TiantaiDash_v" + Version);

        static string ProjectPath(string relative)
        {
            string root = Directory.GetParent(Application.dataPath).FullName;
            return Path.GetFullPath(Path.Combine(root, relative));
        }
    }
}
