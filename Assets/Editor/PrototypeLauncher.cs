using System.IO;
using DestroyTheMountain.Mountain;
using DestroyTheMountain.Player;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace DestroyTheMountain.Editor
{
    internal static class PrototypeLauncher
    {
        private const string Menu = "Tools/Destroy the Mountain/";
        private const string LastScene = "DTM.PrototypeScene";

        internal static void Remember(string path) =>
            EditorUserSettings.SetConfigValue(LastScene, AssetDatabase.AssetPathToGUID(path));

        [MenuItem(Menu + "Play Prototype", false, 1)]
        private static void Play()
        {
            if (Prepare(false)) EditorApplication.isPlaying = true;
        }

        // Shared batch startup for Windows and macOS. A fresh checkout can start with the
        // legacy input backend. Change it once and let the script restart Unity.
        public static void BuildBatch() => RunBatch(false);
        public static void BuildMacBatch() => RunBatch(true);

        private static void RunBatch(bool mac)
        {
            if (!Application.isBatchMode) throw new System.InvalidOperationException("Batch mode required.");
#if !ENABLE_INPUT_SYSTEM
            var player = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            var input = player.FindProperty("activeInputHandler");
            if (input == null || input.intValue != 0)
                throw new System.InvalidOperationException("Enable Input System in Player Settings, then restart Unity.");
            input.intValue = 2;
            player.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            EditorApplication.Exit(42);
#else
            BuildDesktop(mac);
#endif
        }

        [MenuItem(Menu + "Build Windows x64", false, 2)]
        private static void BuildWindows() => BuildDesktop(false);

#if UNITY_EDITOR_OSX
        [MenuItem(Menu + "Build macOS Apple Silicon", false, 3)]
        private static void BuildMac() => BuildDesktop(true);
#endif

        private static void BuildDesktop(bool mac)
        {
            var target = mac ? BuildTarget.StandaloneOSX : BuildTarget.StandaloneWindows64;
            string platform = mac ? "macOS" : "Windows";
            if (mac && Application.platform != RuntimePlatform.OSXEditor)
            {
                Error("Для проверки и упаковки Apple Silicon запусти сборку на Mac.");
                return;
            }
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, target))
            {
                Error($"В Unity Hub установи {platform} Build Support для текущей версии Unity.");
                return;
            }
            if (!Prepare(true))
            {
                if (Application.isBatchMode) throw new System.InvalidOperationException("Scene preparation failed.");
                return;
            }

            var token = Application.isBatchMode ? System.Environment.GetEnvironmentVariable("DTM_BUILD_ID") : null;
            var root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            var folder = Path.Combine(root, "Builds", (mac ? "macOS-arm64-" : "Windows-") + WindowsPackage.BuildId(token));
            if (Directory.Exists(folder)) throw new IOException("Папка сборки уже существует.");
            Directory.CreateDirectory(folder);
            var player = Path.Combine(folder, WindowsPackage.PlayerName + (mac ? ".app" : ".exe"));
            var options = new BuildPlayerOptions
            {
                scenes = new[] { SceneManager.GetActiveScene().path },
                locationPathName = player,
                target = target,
                options = BuildOptions.StrictMode
            };
            var report = mac ? BuildAppleSilicon(options) : BuildPipeline.BuildPlayer(options);
            if (report == null || report.summary.result != BuildResult.Succeeded ||
                !(mac ? Directory.Exists(player) : File.Exists(player)))
            {
                Error($"Сборка {platform} не завершена. Подробности в Console.");
                return;
            }
            var zip = mac ? PackageMac(root, player) : WindowsPackage.Pack(folder);
            Debug.Log($"Готова сборка {platform} — {player}\nАрхив для игроков — {zip}");
            if (!Application.isBatchMode) EditorUtility.RevealInFinder(zip);
        }

        private static BuildReport BuildAppleSilicon(BuildPlayerOptions options)
        {
            const string platform = "OSXUniversal";
            var previous = EditorUserBuildSettings.GetPlatformSettings(platform, "Architecture");
            var microphone = PlayerSettings.macOS.microphoneUsageDescription;
            try
            {
                EditorUserBuildSettings.SetPlatformSettings(platform, "Architecture", "ARM64");
                PlayerSettings.macOS.microphoneUsageDescription = "Микрофон нужен для голосового чата с другими игроками.";
                return BuildPipeline.BuildPlayer(options);
            }
            finally
            {
                EditorUserBuildSettings.SetPlatformSettings(platform, "Architecture", previous);
                PlayerSettings.macOS.microphoneUsageDescription = microphone;
            }
        }

        private static string PackageMac(string root, string player)
        {
            var start = new System.Diagnostics.ProcessStartInfo("/bin/bash", "Tools/PackageMac.sh")
            {
                WorkingDirectory = root, UseShellExecute = false, RedirectStandardError = true
            };
            start.EnvironmentVariables["DTM_MAC_APP"] = player;
            using var process = System.Diagnostics.Process.Start(start);
            string errors = process.StandardError.ReadToEnd();
            process.WaitForExit();
            var folder = new DirectoryInfo(Path.GetDirectoryName(player));
            var zip = Path.Combine(folder.Parent.FullName, WindowsPackage.PlayerName + "-" + folder.Name + ".zip");
            if (process.ExitCode != 0 || !File.Exists(zip))
                throw new IOException("Ошибка упаковки macOS. " + errors);
            return zip;
        }

        [MenuItem(Menu + "Play Prototype", true)]
        [MenuItem(Menu + "Build Windows x64", true)]
#if UNITY_EDITOR_OSX
        [MenuItem(Menu + "Build macOS Apple Silicon", true)]
#endif
        private static bool CanLaunch() => !EditorApplication.isPlayingOrWillChangePlaymode &&
            !EditorApplication.isCompiling && !BuildPipeline.isBuildingPlayer;

        private static bool Prepare(bool building)
        {
#if !ENABLE_INPUT_SYSTEM
            if (!Application.isBatchMode) SettingsService.OpenProjectSettings("Project/Player");
            return Error("В Player → Other Settings выбери Active Input Handling → Both или Input System Package (New). Перезапусти редактор.");
#else
            if (!CanLaunch()) return false;
            var scene = SceneManager.GetActiveScene();
            if (!Find<TrailMenu>(scene))
            {
                var guid = EditorUserSettings.GetConfigValue(LastScene);
                string path = string.IsNullOrEmpty(guid) ? null : AssetDatabase.GUIDToAssetPath(guid);
                if (string.IsNullOrEmpty(path) || !AssetDatabase.LoadAssetAtPath<SceneAsset>(path))
                {
                    if (!PrototypeSceneBuilder.TryCreate()) return false;
                    scene = SceneManager.GetActiveScene();
                }
                else
                {
                    if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
                    scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                }
            }

            var menu = Find<TrailMenu>(scene);
            var mountain = Find<DestructibleMountain>(scene);
            if (!menu || !mountain || !menu.GetComponentInChildren<Camera>() ||
                !menu.GetComponent<PrototypeFirstPersonController>() || !menu.GetComponent<MiningPanel>() ||
                !menu.GetComponent<PrototypePickaxe>() || !menu.GetComponent<DrillCrawler>() ||
                !menu.GetComponent<IndustrialTools>() || !mountain.GetComponent<MountainSave>() ||
                new SerializedObject(menu).FindProperty("save").objectReferenceValue != mountain.GetComponent<MountainSave>() ||
                !new SerializedObject(mountain).FindProperty("bake").objectReferenceValue)
                return Error("Сцена неполная. Создай новую через Tools → Destroy the Mountain → Create Prototype Scene.");
            if (!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset))
                return Error("Выбери URP в Graphics и Quality.");
            if (building && (scene.isDirty || string.IsNullOrEmpty(scene.path)))
            {
                if ((!Application.isBatchMode && !EditorUtility.DisplayDialog("Destroy the Mountain", "Сохранить текущую сцену перед сборкой?", "Сохранить", "Отмена"))
                    || !EditorSceneManager.SaveScene(scene)) return false;
            }
            return true;
#endif
        }

        private static T Find<T>(Scene scene) where T : Component
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                var component = root.GetComponentInChildren<T>();
                if (component) return component;
            }
            return null;
        }

        private static bool Error(string message)
        {
            if (Application.isBatchMode) throw new System.InvalidOperationException(message);
            Debug.LogError(message);
            EditorUtility.DisplayDialog("Destroy the Mountain", message, "OK");
            return false;
        }
    }
}
