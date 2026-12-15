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
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var lightObject = new GameObject("Sun");
            var sun = lightObject.AddComponent<Light>();
            sun.type = LightType.Directional;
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
            groundRenderer.sharedMaterial = MakeMaterial(new Color(.29f, .53f, .24f));

            var mountain = new GameObject("Destructible Mountain");
            var component = mountain.AddComponent<DestructibleMountain>();
            var mountainMaterial = MakeMaterial(new Color(.58f, .54f, .5f));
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
            EditorSceneManager.SaveScene(scene, folder + "/Prototype.unity");
            Selection.activeObject = player;
            Debug.Log("Prototype scene created. Press Play to test terrain digging.");
        }

        private static Material MakeMaterial(Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) shader = Shader.Find("Standard");
            var material = new Material(shader);
            material.color = color;
            return material;
        }
    }
}
#endif
