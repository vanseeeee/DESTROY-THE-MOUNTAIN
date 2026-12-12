#if UNITY_EDITOR
using DestroyTheMountain.Mountain;
using DestroyTheMountain.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace DestroyTheMountain.Editor
{
    public static class PrototypeSceneBuilder
    {
        [MenuItem("Tools/Destroy the Mountain/Create Prototype Scene")]
        public static void Create()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!GraphicsSettings.currentRenderPipeline)
            {
                Debug.LogError("Assign a URP asset in Graphics settings before creating the scene.");
                return;
            }
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var lightObject = new GameObject("Sun");
            var sun = lightObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(.73f, .84f, .92f);
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = .009f;
            sun.intensity = 1.6f;
            sun.color = new Color(1f, .91f, .76f);
            lightObject.transform.rotation = Quaternion.Euler(42f, -35f, 0f);
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.48f, .64f, .74f);

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Prototype Ground";
            ground.transform.localScale = Vector3.one * 12f;
            var groundRenderer = ground.GetComponent<Renderer>();
            groundRenderer.sharedMaterial = MakeMaterial("Meadow", "Universal Render Pipeline/Lit", new Color(.48f, .69f, .31f));

            var mountain = new GameObject("Destructible Mountain");
            var component = mountain.AddComponent<DestructibleMountain>();
            var mountainMaterial = MakeMaterial("Strata", "Mountain/Strata", Color.white);
            var serialized = new SerializedObject(component);
            serialized.FindProperty("surfaceMaterial").objectReferenceValue = mountainMaterial;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var player = new GameObject("Player");
            player.transform.position = new Vector3(0f, 2f, -34f);
            var controller = player.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = .35f;
            controller.center = new Vector3(0f, .9f, 0f);
            var cameraObject = new GameObject("Player Camera");
            cameraObject.transform.SetParent(player.transform);
            cameraObject.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            var camera = cameraObject.AddComponent<Camera>();
            camera.tag = "MainCamera";
            cameraObject.AddComponent<AudioListener>();
            player.AddComponent<PrototypeFirstPersonController>();
            player.AddComponent<PrototypePickaxe>();

            var folder = "Assets/Scenes";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets", "Scenes");
            EditorSceneManager.SaveScene(scene, AssetDatabase.GenerateUniqueAssetPath(folder + "/Prototype.unity"));
            Selection.activeObject = player;
            Debug.Log("Prototype scene created. Press Play to test terrain digging.");
        }

        private static Material MakeMaterial(string name, string shaderName, Color color)
        {
            string path = $"Assets/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material) return material;
            material = new Material(Shader.Find(shaderName));
            if (material.HasProperty("_BaseColor")) material.color = color;
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}
#endif
