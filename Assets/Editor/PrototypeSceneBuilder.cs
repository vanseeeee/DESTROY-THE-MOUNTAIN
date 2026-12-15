#if UNITY_EDITOR
using DestroyTheMountain.Mountain;
using DestroyTheMountain.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DestroyTheMountain.Editor
{
    public static class PrototypeSceneBuilder
    {
        [MenuItem("Tools/Destroy the Mountain/Create Prototype Scene")]
        public static void Create() => TryCreate();

        internal static bool TryCreate()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
            if (!GraphicsSettings.currentRenderPipeline) CreatePipeline();
            else if (!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset))
            {
                Debug.LogError("The active pipeline is incompatible. Select URP in Graphics and Quality settings.");
                return false;
            }
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var lightObject = new GameObject("Sun");
            var sun = lightObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = .86f;
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(.73f, .84f, .92f);
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = .00112f;
            RenderSettings.skybox = MakeMaterial("SummerSky", "Mountain/Summer Sky", Color.white);
            sun.intensity = 1.46f;
            sun.color = new Color(1f, .925f, .804f);
            lightObject.transform.rotation = Quaternion.Euler(42f, -35f, 0f);
            RenderSettings.sun = sun;
            lightObject.AddComponent<ValleyClock>();
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.48f, .64f, .74f);

            const string folder = "Assets/Scenes";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets", "Scenes");
            BuildValley(folder);
            var counter = BuildDepot(folder);

            var mountain = new GameObject("Destructible Mountain");
            var component = mountain.AddComponent<DestructibleMountain>();
            var save=mountain.AddComponent<MountainSave>();
            var mountainMaterial = MakeMaterial("Strata", "Mountain/Strata", Color.white);
            var serialized = new SerializedObject(component);
            serialized.FindProperty("surfaceMaterial").objectReferenceValue = mountainMaterial;
            var path = AssetDatabase.GenerateUniqueAssetPath(folder + "/Mountain.asset");
            var bake = MountainBake.Create(serialized.FindProperty("seed").intValue, path);
            serialized.FindProperty("bake").objectReferenceValue = bake;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var player = new GameObject("Player");
            // The service window is on the depot’s local -Z face. Keep all four
            // starting slots between the awning and the maximum rock footprint.
            var start = counter.position - counter.forward * 4f;
            start.y = .08f;
            player.transform.SetPositionAndRotation(start, Quaternion.LookRotation(-counter.forward));
            var controller = player.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = .35f;
            controller.center = new Vector3(0f, .9f, 0f);
            var cameraObject = new GameObject("Player Camera");
            cameraObject.transform.SetParent(player.transform,false);
            cameraObject.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            var camera = cameraObject.AddComponent<Camera>();
            camera.farClipPlane = 1800f;
            camera.tag = "MainCamera";
            cameraObject.AddComponent<AudioListener>();
            player.AddComponent<PrototypeFirstPersonController>();
            var panel = new SerializedObject(player.AddComponent<MiningPanel>());
            panel.FindProperty("mountain").objectReferenceValue = component;
            panel.FindProperty("counter").objectReferenceValue = counter;
            panel.FindProperty("view").objectReferenceValue = camera;
            panel.ApplyModifiedPropertiesWithoutUndo();
            var pickaxe = new SerializedObject(player.AddComponent<PrototypePickaxe>());
            pickaxe.FindProperty("progressSource").objectReferenceValue = component;
            pickaxe.ApplyModifiedPropertiesWithoutUndo();
            BuildRig(folder,player,component,camera);
            var menu=new SerializedObject(player.AddComponent<TrailMenu>());
            menu.FindProperty("save").objectReferenceValue=save;
            menu.ApplyModifiedPropertiesWithoutUndo();
            component.SetObserver(player.transform);
            EditorUtility.SetDirty(component);

            if (!EditorSceneManager.SaveScene(scene, AssetDatabase.GenerateUniqueAssetPath(folder + "/Prototype.unity")))
            {
                Debug.LogError("Не удалось сохранить сцену прототипа.");
                return false;
            }
            PrototypeLauncher.Remember(scene.path);
            Selection.activeObject = player;
            Debug.Log("Prototype scene created. Press Play to test terrain digging.");
            return true;
        }

        private static void BuildRig(string folder, GameObject player, DestructibleMountain mountain, Camera camera)
        {
            var material = MakeMaterial("Valley","Mountain/Valley",Color.white);
            GameObject Part(Mesh mesh, Transform parent, Vector3 position)
            {
                AssetDatabase.CreateAsset(mesh,AssetDatabase.GenerateUniqueAssetPath(folder+"/"+mesh.name+".asset"));
                var part = new GameObject(mesh.name);
                part.transform.SetParent(parent,false);
                part.transform.localPosition = position;
                part.AddComponent<MeshFilter>().sharedMesh = mesh;
                part.AddComponent<MeshRenderer>().sharedMaterial = material;
                return part;
            }

            var home = new Vector3(-10,0,-440);
            var bay = Part(new RigBuilder().Garage(),null,home);
            bay.AddComponent<MeshCollider>().sharedMesh = bay.GetComponent<MeshFilter>().sharedMesh;
            var crawler = new GameObject("Crawler");
            crawler.transform.position=home;
            var frame = Part(new RigBuilder().Chassis(),crawler.transform,Vector3.zero);
            var belts = Part(new RigBuilder().Belts(),frame.transform,Vector3.zero);
            var gear = new SerializedObject(crawler.AddComponent<CrawlerRunningGear>());
            gear.FindProperty("carriage").objectReferenceValue=frame.transform;
            gear.FindProperty("belts").objectReferenceValue=belts.GetComponent<MeshFilter>();
            gear.ApplyModifiedPropertiesWithoutUndo();
            var rotor = Part(new RigBuilder().Rotor(),frame.transform,DrillCrawler.Mount);
            var cutter=MakeMaterial("Cutter","Mountain/Valley",Color.white);
            cutter.SetFloat("_Metal",1);
            EditorUtility.SetDirty(cutter);
            AssetDatabase.SaveAssetIfDirty(cutter);
            rotor.GetComponent<MeshRenderer>().sharedMaterial=cutter;
            var dash = Part(new RigBuilder().Console(),frame.transform,new Vector3(0,2.14f,.84f));
            dash.transform.localRotation = Quaternion.Euler(24,0,0);
            var cab = new SerializedObject(crawler.AddComponent<CrawlerCab>());
            var clusterMesh = dash.GetComponent<MeshFilter>().sharedMesh;
            var digits = cab.FindProperty("digits");
            digits.arraySize = 10;
            for (int i=0;i<10;i++)
            {
                Mesh digit = new RigBuilder().Digit(i);
                AssetDatabase.AddObjectToAsset(digit,clusterMesh);
                digits.GetArrayElementAtIndex(i).objectReferenceValue = digit;
            }
            for (int s=-1;s<=1;s+=2)
            {
                var stick = Part(new RigBuilder().Stick(),frame.transform,new Vector3(s*.49f,2,.302f));
                var needle = Part(new RigBuilder().Pointer(),dash.transform,new Vector3(s*.327f,0,-.062f));
                needle.transform.localRotation = Quaternion.Euler(0,0,210);
                var number = new GameObject(s<0 ? "Tens" : "Units");
                number.transform.SetParent(dash.transform,false);
                number.transform.localPosition = new Vector3(s*.043f,.003f,-.051f);
                var filter = number.AddComponent<MeshFilter>();
                filter.sharedMesh = (Mesh)digits.GetArrayElementAtIndex(0).objectReferenceValue;
                number.AddComponent<MeshRenderer>().sharedMaterial = material;
                cab.FindProperty(s<0 ? "leftStick" : "rightStick").objectReferenceValue = stick.transform;
                cab.FindProperty(s<0 ? "rotorGauge" : "loadGauge").objectReferenceValue = needle.transform;
                cab.FindProperty(s<0 ? "tens" : "units").objectReferenceValue = filter;
            }
            cab.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(clusterMesh);
            AssetDatabase.SaveAssetIfDirty(clusterMesh);
            var industry = new SerializedObject(player.AddComponent<IndustrialTools>());
            var pods = industry.FindProperty("moles");
            pods.arraySize=2;
            for (int i=0;i<2;i++)
            {
                var head=Part(new RigBuilder().Emitter(i==1),frame.transform,rotor.transform.localPosition);
                head.SetActive(false);
                industry.FindProperty(i==0 ? "laser" : "array").objectReferenceValue=head.transform;
                var pod=Part(new RigBuilder().Drone(),null,home);
                var bit=Object.Instantiate(rotor,pod.transform,false);
                bit.transform.localPosition=Vector3.forward*.14f;
                bit.transform.localScale=Vector3.one*.64f;
                pod.SetActive(false);
                pods.GetArrayElementAtIndex(i).objectReferenceValue=pod.transform;
            }
            // Install after copying the short bits for the autonomous drills.
            var spindle=Part(new RigBuilder().Spindle(),rotor.transform,Vector3.zero);
            spindle.GetComponent<MeshRenderer>().sharedMaterial=cutter;
            industry.FindProperty("mountain").objectReferenceValue=mountain;
            industry.FindProperty("view").objectReferenceValue=camera;
            industry.FindProperty("rotor").objectReferenceValue=rotor.transform;
            industry.ApplyModifiedPropertiesWithoutUndo();
            var drive = crawler.AddComponent<CharacterController>();
            drive.height = 3.4f;
            drive.center = Vector3.up*1.7f;
            drive.radius = 1.65f;
            drive.slopeLimit = 32;
            drive.stepOffset = .34f;
            var rig = new SerializedObject(player.AddComponent<DrillCrawler>());
            rig.FindProperty("hasSpindle").boolValue=true;
            rig.FindProperty("drive").objectReferenceValue = drive;
            rig.FindProperty("rotor").objectReferenceValue = rotor.transform;
            rig.FindProperty("mountain").objectReferenceValue = mountain;
            rig.FindProperty("view").objectReferenceValue = camera;
            rig.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreatePipeline()
        {
            var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(renderer, AssetDatabase.GenerateUniqueAssetPath("Assets/ValleyRenderer.asset"));
            var pipeline = UniversalRenderPipelineAsset.Create(renderer);
            pipeline.shadowDistance = 70;
            pipeline.shadowCascadeCount = 3;
            var settings = new SerializedObject(pipeline);
            var soft = settings.FindProperty("m_SoftShadowsSupported");
            if (soft != null) soft.boolValue = true;
            settings.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(pipeline, AssetDatabase.GenerateUniqueAssetPath("Assets/ValleyPipeline.asset"));
            GraphicsSettings.defaultRenderPipeline = pipeline;
        }

        private static Transform BuildDepot(string folder)
        {
            var mesh = new DepotBuilder().Build();
            AssetDatabase.CreateAsset(mesh, AssetDatabase.GenerateUniqueAssetPath(folder + "/Depot.asset"));
            var depot = new GameObject("Trailhead depot");
            depot.transform.SetPositionAndRotation(new Vector3(0,0,-453), Quaternion.Euler(0,180,0));
            depot.AddComponent<MeshFilter>().sharedMesh = mesh;
            depot.AddComponent<MeshRenderer>().sharedMaterial = MakeMaterial("Valley", "Mountain/Valley", Color.white);
            depot.AddComponent<MeshCollider>().sharedMesh = mesh;
            var counter = new GameObject("Trade counter").transform;
            counter.SetParent(depot.transform, false);
            counter.localPosition = new Vector3(-.85f,1.1f,-2.5f);
            return counter;
        }

        private static void BuildValley(string folder)
        {
            var land = MakeMaterial("Valley", "Mountain/Valley", Color.white);
            var grass = MakeMaterial("Grass", "Mountain/Valley", Color.white);
            grass.SetFloat("_Cull", (float)CullMode.Off);
            grass.SetFloat("_Wind", .068f);
            EditorUtility.SetDirty(grass);

            Mesh ground = ValleyBuilder.Ground();
            AssetDatabase.CreateAsset(ground, AssetDatabase.GenerateUniqueAssetPath(folder + "/Valley.asset"));
            var valley = new GameObject("Summer valley");
            valley.AddComponent<MeshFilter>().sharedMesh = ground;
            valley.AddComponent<MeshRenderer>().sharedMaterial = land;
            valley.AddComponent<MeshCollider>().sharedMesh = ground;
            var cascade = ValleyBuilder.Cascade(ground);
            AssetDatabase.AddObjectToAsset(cascade, ground);
            var lake = new GameObject(cascade.name);
            lake.transform.SetParent(valley.transform,false);
            lake.AddComponent<MeshFilter>().sharedMesh = cascade;
            var surface = lake.AddComponent<MeshRenderer>();
            surface.sharedMaterial = MakeMaterial("Cascade", "Mountain/Cascade", Color.white);
            surface.shadowCastingMode = ShadowCastingMode.Off;
            void Site(Mesh part,float x,float z,bool water=false)
            {
                AssetDatabase.AddObjectToAsset(part,ground);
                var site=new GameObject(part.name);
                site.transform.SetParent(valley.transform,false);
                site.transform.localPosition=new Vector3(x,0,z);
                site.AddComponent<MeshFilter>().sharedMesh=part;
                var renderer=site.AddComponent<MeshRenderer>();
                renderer.sharedMaterial=water ? surface.sharedMaterial : land;
                if (water) renderer.shadowCastingMode=ShadowCastingMode.Off;
                else site.AddComponent<MeshCollider>().sharedMesh=part;
            }
            Site(new CaveSites().Pool(17,14),54,-326,true);
            Site(new CaveSites().Pool(12,10),-179,126,true);
            Site(new CaveSites().Fossil(),-78,-241);
            Site(new CaveSites().Bunker(),178,-110);
            Site(new CaveSites().Saucer(),-153,100);
            foreach (var mesh in ValleyBuilder.Vegetation(ground))
            {
                AssetDatabase.AddObjectToAsset(mesh, ground);
                var tile = new GameObject(mesh.name);
                tile.transform.SetParent(valley.transform, false);
                tile.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = tile.AddComponent<MeshRenderer>();
                bool isGrass = mesh.name.StartsWith("Grass_");
                renderer.sharedMaterial = isGrass ? grass : land;
                if (isGrass || mesh.name=="Distant ridges") renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
            EditorUtility.SetDirty(ground);
            AssetDatabase.SaveAssetIfDirty(ground);
            AssetDatabase.SaveAssetIfDirty(grass);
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
