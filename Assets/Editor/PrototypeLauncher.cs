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

        // Entry point for BuildWindows.cmd. A fresh checkout can start with the
        // legacy input backend. Change it once and let the script restart Unity.
        public static void BuildBatch()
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
            BuildWindows();
#endif
        }

        [MenuItem(Menu + "Build Windows x64", false, 2)]
        private static void BuildWindows()
        {
            const BuildTarget target = BuildTarget.StandaloneWindows64;
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, target))
            {
                Error("В Unity Hub установи модуль Windows Build Support для текущей версии Unity.");
                return;
            }
            if (!Prepare(true))
            {
                if (Application.isBatchMode) throw new System.InvalidOperationException("Scene preparation failed.");
                return;
            }

            // Build only the validated scene, without modifying the user's build profile.
            var folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds",
                "Windows-" + System.DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")));
            if (Directory.Exists(folder)) throw new IOException("Папка сборки уже существует.");
            Directory.CreateDirectory(folder);
            var exe = Path.Combine(folder, "DestroyTheMountain.exe");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { SceneManager.GetActiveScene().path },
                locationPathName = exe,
                target = target,
                options = BuildOptions.StrictMode
            });
            if (report == null || report.summary.result != BuildResult.Succeeded || !File.Exists(exe))
            {
                Error("Сборка Windows не завершена. Подробности в Console.");
                return;
            }
            Debug.Log("Готова сборка Windows x64 — " + exe);
            if (Application.isBatchMode)
            {
                if (!File.Exists(Path.Combine(folder,"UnityPlayer.dll")) ||
                    !Directory.Exists(Path.Combine(folder,"DestroyTheMountain_Data")))
                    throw new IOException("Incomplete Windows player.");
                File.WriteAllText(Path.Combine(folder,"BUILD_OK.txt"),"Windows x64");
            }
            else EditorUtility.RevealInFinder(exe);
        }

        [MenuItem(Menu + "Play Prototype", true)]
        [MenuItem(Menu + "Build Windows x64", true)]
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
