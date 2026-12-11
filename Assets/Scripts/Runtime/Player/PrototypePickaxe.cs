using DestroyTheMountain.Mountain;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DestroyTheMountain.Player
{
    public sealed class PrototypePickaxe : MonoBehaviour
    {
        [SerializeField] private Camera playerCamera;
        [SerializeField] private float reach = 5f;
        [SerializeField] private float digRadius = 2.5f;
        [SerializeField] private float digStrength = 4f;
        [SerializeField] private float cooldown = .27f;
        private float nextDigAt, swingAt = -100f;
        private Transform tool;
        private Material wood, steel, dust;
        private ParticleSystem impact;
        private readonly Vector3 rest = new Vector3(.34f,-.28f,.65f);

        private void Awake()
        {
            if (!playerCamera) playerCamera = GetComponentInChildren<Camera>();
            if (!playerCamera) return;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) shader = Shader.Find("Standard");
            wood = new Material(shader) { color = new Color(.35f,.19f,.08f) };
            steel = new Material(shader) { color = new Color(.35f,.4f,.44f) };
            steel.SetFloat("_Metallic", .65f);
            tool = new GameObject("Prototype Pickaxe Viewmodel").transform;
            tool.SetParent(playerCamera.transform,false);
            tool.localPosition = rest;
            Part(PrimitiveType.Cylinder, new Vector3(0,.04f,0), new Vector3(.045f,.28f,.045f), Quaternion.identity,wood);
            Part(PrimitiveType.Cube,new Vector3(0,.31f,0),new Vector3(.32f,.065f,.075f),Quaternion.identity,steel);
            Part(PrimitiveType.Cube,new Vector3(-.19f,.27f,0),new Vector3(.14f,.045f,.055f),Quaternion.Euler(0,0,35),steel);
            Part(PrimitiveType.Cube,new Vector3(.19f,.27f,0),new Vector3(.14f,.045f,.055f),Quaternion.Euler(0,0,-35),steel);
            var fx = new GameObject("Rock Impact FX");
            fx.transform.SetParent(transform,false);
            impact = fx.AddComponent<ParticleSystem>();
            impact.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = impact.main;
            main.loop = false; main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.25f,.65f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f,4f);
            main.startSize = new ParticleSystem.MinMaxCurve(.035f,.12f);
            main.startColor = new Color(.64f,.55f,.43f);
            main.gravityModifier = .65f; main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 256;
            var emission = impact.emission; emission.enabled = false;
            var shape = impact.shape; shape.enabled = false;
            dust = new Material(shader) { color = Color.white };
            var renderer = impact.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            var temporary = GameObject.CreatePrimitive(PrimitiveType.Cube);
            renderer.mesh = temporary.GetComponent<MeshFilter>().sharedMesh;
            Destroy(temporary);
            renderer.sharedMaterial = dust;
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

        private void Update()
        {
            if (!playerCamera) return;
            if (tool)
            {
                float t = Mathf.Clamp01((Time.time-swingAt)/Mathf.Max(.01f,cooldown));
                float swing = Mathf.Sin(t*Mathf.PI);
                tool.localPosition = rest + new Vector3(-.09f,-.06f,.13f)*swing;
                tool.localRotation = Quaternion.Euler(-12f+65f*swing, -15f, -24f+25f*swing);
            }
            if (Cursor.lockState != CursorLockMode.Locked || Mouse.current?.leftButton.isPressed != true ||
                Time.time < nextDigAt) return;
            nextDigAt = Time.time + cooldown;
            swingAt = Time.time;
            if (Physics.Raycast(playerCamera.transform.position, playerCamera.transform.forward,
                out RaycastHit hit, reach) &&
                hit.collider.GetComponentInParent<DestructibleMountain>() is DestructibleMountain mountain)
            {
                mountain.ApplyDig(new DigCommand(hit.point,digRadius,digStrength));
                if (impact)
                {
                    for (int i=0;i<16;i++)
                    {
                        var particle = new ParticleSystem.EmitParams {
                            position = hit.point + hit.normal*.05f,
                            velocity = hit.normal*Random.Range(1f,3f)+Random.insideUnitSphere*2f
                        };
                        impact.Emit(particle,1);
                    }
                }
            }
        }

        private void OnGUI()
        {
            if (Cursor.lockState != CursorLockMode.Locked || Event.current.type != EventType.Repaint) return;
            float x=Screen.width*.5f, y=Screen.height*.5f;
            Color previous=GUI.color;
            GUI.color=new Color(0,0,0,.65f);
            GUI.DrawTexture(new Rect(x-7,y-2,14,4),Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(x-2,y-7,4,14),Texture2D.whiteTexture);
            GUI.color=Color.white;
            GUI.DrawTexture(new Rect(x-6,y-1,12,2),Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(x-1,y-6,2,12),Texture2D.whiteTexture);
            GUI.color=previous;
        }

        private void OnDestroy()
        {
            if (tool) Destroy(tool.gameObject);
            if (impact) Destroy(impact.gameObject);
            if (wood) Destroy(wood);
            if (steel) Destroy(steel);
            if (dust) Destroy(dust);
        }
    }
}
