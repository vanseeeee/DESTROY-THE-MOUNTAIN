using DestroyTheMountain.Mountain;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DestroyTheMountain.Player
{
    [DefaultExecutionOrder(50)]
    public sealed class PrototypePickaxe : MonoBehaviour
    {
        [SerializeField] private Camera playerCamera;
        [SerializeField] private float reach = 5f;
        [SerializeField] private float digRadius = 3.2f;
        [SerializeField] private float digStrength = 4f;
        [SerializeField] private float cooldown = .27f;
        [SerializeField] private GameObject viewmodelPrefab;
        private MiningPanel panel;
        private int headLevel = -1;
        private float SwingDuration => cooldown / (progressSource ? progressSource.Inventory.SpeedFactor : 1);
        private bool pendingHit;
        [SerializeField] private DestructibleMountain progressSource;
        private int displayedSamples;
        private string excavation;
        private GUIStyle readout;
        private float nextDigAt, swingAt = -100f;
        private Transform tool;
        private Material wood, steel, glove;
        private Mesh headMesh;
        private RockImpact impact;
        private PrototypeFirstPersonController motor;
        private readonly Vector3 rest = new Vector3(.32f,-.25f,.76f);

        private void Awake()
        {
            if (!playerCamera) playerCamera = GetComponentInChildren<Camera>();
            if (!playerCamera) return;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) shader = Shader.Find("Standard");
            wood = new Material(shader) { color = new Color(.35f,.19f,.08f) };
            steel = new Material(shader) { color = new Color(.35f,.4f,.44f) };
            steel.SetFloat("_Metallic", .35f);
            steel.SetFloat("_Smoothness", .28f);
            glove = new Material(shader) { color = new Color(.12f,.15f,.17f) };
            tool = new GameObject("Prototype Pickaxe Viewmodel").transform;
            tool.SetParent(playerCamera.transform,false);
            tool.localPosition = rest;
            bool useBundledModel = !viewmodelPrefab;
            if (useBundledModel) viewmodelPrefab = Resources.Load<GameObject>("Tools/Pickaxe");
            if (viewmodelPrefab)
            {
                var model = Instantiate(viewmodelPrefab, tool, false);
                foreach (var col in model.GetComponentsInChildren<Collider>()) col.enabled = false;
                foreach (var rend in model.GetComponentsInChildren<Renderer>())
                {
                    rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    if (!useBundledModel) continue;
                    var materials = rend.sharedMaterials;
                    for (int i = 0; i < materials.Length; i++)
                        materials[i] = materials[i] && materials[i].name.Contains("Steel") ? steel : wood;
                    rend.sharedMaterials = materials;
                }
            }
            else
            {
                Part(PrimitiveType.Cylinder, new Vector3(0,.04f,0), new Vector3(.034f,.31f,.034f), Quaternion.identity,wood);
                Part(PrimitiveType.Cylinder, new Vector3(0,.30f,0), new Vector3(.052f,.045f,.052f), Quaternion.identity,steel);
                BuildHead();
                Part(PrimitiveType.Capsule,new Vector3(.015f,-.19f,-.025f),new Vector3(.105f,.075f,.09f),Quaternion.Euler(0,0,18),glove);
                Part(PrimitiveType.Capsule,new Vector3(.07f,-.31f,-.055f),new Vector3(.12f,.16f,.11f),Quaternion.Euler(0,0,25),glove);
            }
            impact = new RockImpact(transform, shader);
            motor = GetComponent<PrototypeFirstPersonController>();
            panel = GetComponent<MiningPanel>();
        }

        private void BuildHead()
        {
            // Head runs along local Z, with the long pointed end facing forward.
            float[] z = {-.23f,-.15f,-.065f,.065f,.17f,.29f,.39f};
            float[] y = {.27f,.30f,.34f,.34f,.32f,.27f,.21f};
            float[] w = {.047f,.043f,.039f,.037f,.028f,.014f,.001f};
            float[] h = {.014f,.023f,.035f,.035f,.025f,.013f,.001f};
            var vertices = new System.Collections.Generic.List<Vector3>();
            var triangles = new System.Collections.Generic.List<int>();
            for(int i=0;i<z.Length;i++)
            {
                vertices.Add(new Vector3(-w[i],y[i]-h[i],z[i]));
                vertices.Add(new Vector3(w[i],y[i]-h[i],z[i]));
                vertices.Add(new Vector3(w[i],y[i]+h[i],z[i]));
                vertices.Add(new Vector3(-w[i],y[i]+h[i],z[i]));
            }
            for(int i=0;i<z.Length-1;i++)
            for(int j=0;j<4;j++)
            {
                int a=i*4+j,b=i*4+(j+1)%4,c=a+4,d=b+4;
                triangles.Add(a);triangles.Add(c);triangles.Add(b);
                triangles.Add(b);triangles.Add(c);triangles.Add(d);
            }
            int k=(z.Length-1)*4;
            triangles.AddRange(new[]{0,2,1,0,3,2,k,k+1,k+2,k,k+2,k+3});
            headMesh=new Mesh {name="Forged pickaxe head"};
            headMesh.SetVertices(vertices);headMesh.SetTriangles(triangles,0);
            headMesh.RecalculateNormals();headMesh.RecalculateBounds();
            var obj=new GameObject("Forged steel head");
            obj.transform.SetParent(tool,false);
            obj.transform.localRotation = Quaternion.identity;
            obj.AddComponent<MeshFilter>().sharedMesh=headMesh;
            var renderer=obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=steel;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private void Part(PrimitiveType type, Vector3 pos, Vector3 scale, Quaternion rotation, Material material)
        {
            var part = GameObject.CreatePrimitive(type);
            part.transform.SetParent(tool,false);
            part.transform.localPosition = pos;
            part.transform.localScale = scale;
            part.transform.localRotation = rotation;
            var collider = part.GetComponent<Collider>();
            collider.enabled = false; Destroy(collider);
            var renderer = part.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private void LateUpdate()
        {
            if (panel) panel.AimedOre = null;
            if (!playerCamera) return;
            if (panel && panel.BlocksInput)
            {
                pendingHit = false;
                swingAt = -100f;
                return;
            }
            if (progressSource && headLevel != progressSource.Inventory.Level(Upgrade.Head))
            {
                headLevel = progressSource.Inventory.Level(Upgrade.Head);
                steel.color = Color.Lerp(new Color(.35f,.4f,.44f), new Color(.92f,.65f,.24f), headLevel / 3f);
            }
            if (tool)
            {
                float t = Mathf.Clamp01((Time.time-swingAt)/Mathf.Max(.01f,SwingDuration));
                float strike = t < .25f ? Mathf.SmoothStep(0f,-.35f,t/.25f) :
                    t < .55f ? Mathf.SmoothStep(-.35f,1f,(t-.25f)/.30f) :
                    Mathf.SmoothStep(1f,0f,(t-.55f)/.45f);
                tool.localPosition = rest + new Vector3(-.13f,.025f,.17f)*strike;
                tool.localRotation = Quaternion.SlerpUnclamped(Quaternion.Euler(-12f, -65f, -22f), Quaternion.Euler(24f, -8f, 0f), strike);
            }
            if (Cursor.lockState != CursorLockMode.Locked) { pendingHit = false; return; }
            bool strikeNow = pendingHit && Time.time >= swingAt + Mathf.Max(.01f,SwingDuration)*.55f;
            if (strikeNow) pendingHit = false;
            if (panel || strikeNow) Aim(strikeNow);
            if (Mouse.current?.leftButton.isPressed != true ||
                Time.time < nextDigAt) return;
            nextDigAt = Time.time + SwingDuration;
            swingAt = Time.time;
            pendingHit = true;
        }

        private void Aim(bool strikeNow)
        {
            var eye = playerCamera.transform;
            var ray = new Ray(eye.position, eye.forward);
            bool blocked = Physics.Raycast(ray, out var hit, reach);
            if (progressSource && progressSource.TryCrystal(ray, blocked ? hit.distance : reach, out var ore))
            {
                if (panel) panel.AimedOre = ore.Kind;
                if (strikeNow) Strike(progressSource, ore.DigCenter, ore.Point, ore.Normal, ore.Kind);
                return;
            }
            if (!strikeNow || !blocked) return;
            var mountain = hit.collider.GetComponentInParent<DestructibleMountain>();
            if (mountain) Strike(mountain, hit.point, hit.point, hit.normal, null);
        }

        private void Strike(DestructibleMountain mountain, Vector3 center, Vector3 contact,
            Vector3 normal, Mineral? mineral)
        {
            if (!panel)
            {
                // Older prototype scenes have no station to empty a backpack.
                mountain.ApplyDig(new DigCommand(center, digRadius, digStrength));
            }
            else
            {
                var bag = mountain.Inventory;
                int before = bag.Load;
                var result = mountain.Mine(new DigCommand(center, digRadius * bag.RadiusFactor,
                    digStrength * bag.StrengthFactor));
                if (result == DestructibleMountain.StrikeResult.Full)
                {
                    panel.Notify("Не хватает места · сдайте добычу на станции");
                    return;
                }
                panel.AimedOre = null;
                if (result != DestructibleMountain.StrikeResult.Hit) return;
                if (bag.Load > before) panel.ShowYield(bag.Load - before, mineral);
            }

            progressSource = mountain;
            impact.Play(contact, normal, mineral);
            if (motor) motor.Kick();
        }

        private void OnDisable()
        {
            pendingHit = false;
            if (panel) panel.AimedOre = null;
        }

        private void OnGUI()
        {
            if (Cursor.lockState != CursorLockMode.Locked || Event.current.type != EventType.Repaint) return;
            float x=Screen.width*.5f, y=Screen.height*.5f;
            Color previous=GUI.color;
            if (!panel || !panel.AimedOre.HasValue)
            {
                GUI.color=new Color(0,0,0,.65f);
                GUI.DrawTexture(new Rect(x-7,y-2,14,4),Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(x-2,y-7,4,14),Texture2D.whiteTexture);
                GUI.color=Color.white;
                GUI.DrawTexture(new Rect(x-6,y-1,12,2),Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(x-1,y-6,2,12),Texture2D.whiteTexture);
                GUI.color=previous;
            }
            if (!progressSource || progressSource.RemovedSamples == 0) return;
            if (displayedSamples != progressSource.RemovedSamples)
            {
                displayedSamples = progressSource.RemovedSamples;
                double step = MountainDensity.Spacing;
                double amount = displayedSamples * step * step * step;
                double percent = 100.0 * displayedSamples / progressSource.InitialSamples;
                excavation = $"Добыто  {amount:N0} м³     ·     {percent:F5}%";
            }
            if (readout == null)
            {
                readout = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 16 };
                readout.normal.textColor = Color.white;
            }
            var stats = new Rect(18, Screen.height - 61, 336, 40);
            GUI.color = new Color(.035f, .07f, .085f, .78f);
            GUI.DrawTexture(stats, Texture2D.whiteTexture);
            GUI.color = previous;
            GUI.Label(stats, excavation, readout);
        }

        private void OnDestroy()
        {
            if (tool) Destroy(tool.gameObject);
            impact?.Dispose();
            if (headMesh) Destroy(headMesh);
            if (wood) Destroy(wood);
            if (steel) Destroy(steel);
            if (glove) Destroy(glove);
        }
    }
}
