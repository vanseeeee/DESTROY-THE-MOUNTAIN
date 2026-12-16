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
        private readonly ToolCycle cycle = new ToolCycle();
        private ToolRig rig;
        [SerializeField] private DestructibleMountain progressSource;
        private int displayedSamples = -1;
        private string excavation, percentage;
        private GUIStyle readout;
        private RockImpact impact;
        private PrototypeFirstPersonController motor;
        private void Awake()
        {
            if (!playerCamera) playerCamera = GetComponentInChildren<Camera>();
            if (!playerCamera) return;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) shader = Shader.Find("Standard");
            rig = new ToolRig(playerCamera.transform,viewmodelPrefab);
            impact = new RockImpact(transform, shader);
            industry=GetComponent<IndustrialTools>();
            motor = GetComponent<PrototypeFirstPersonController>();
            panel = GetComponent<MiningPanel>();
        }

        internal void CaveEcho(float amount) => impact?.CaveEcho(amount);

        internal void CrawlerImpact(Vector3 point, Vector3 normal, int tier=1) =>
            impact.Play(point,normal,null,HandTool.Auger,tier);

        private GameObject skiff;
        private Mesh hull;
        private Material paint;
        private IndustrialTools industry;
        private float reload;

        private void FlyMine()
        {
            cycle.Cancel();
            rig.Hide();
            if (!skiff)
            {
                skiff=new GameObject("Sky lift");
                skiff.transform.SetParent(playerCamera.transform,false);
                hull=new ToolGeometry().Skiff();
                skiff.AddComponent<MeshFilter>().sharedMesh=hull;
                paint=new Material(Resources.Load<Shader>("HandTools"));
                skiff.AddComponent<MeshRenderer>().sharedMaterial=paint;
            }
            skiff.SetActive(true);
            skiff.transform.localPosition=new Vector3(0,-1.32f+.015f*Mathf.Sin(3*Time.time),.49f);
            int level=panel.LiftLevel;
            float period=progressSource.Balance.LiftDelay(level);
            panel.Charge=Mathf.Clamp01(1-(reload-Time.time)/period);
            if (Time.time<reload || Mouse.current?.leftButton.isPressed!=true) return;
            var eye=playerCamera.transform;
            var ray=new Ray(eye.position,eye.forward);
            if (!Physics.Raycast(ray,out var hit,32) ||
                hit.collider.GetComponentInParent<DestructibleMountain>()!=progressSource) return;
            float radius=14+level*5;
            var command=new DigCommand(hit.point+ray.direction*(radius*.34f),radius,radius*1.7f);
            if (panel.Guest) panel.Session.Pulse(3,hit.point,ray.direction);
            else if (progressSource.Mine(command)!=DestructibleMountain.StrikeResult.Hit) return;
            reload=Time.time+period;
            panel.Charge=0;
            industry.Trace(eye.TransformPoint(new Vector3(.535f,-.44f,1.44f)),hit.point,false);
            if (panel.Guest) return;
            panel.Session?.Flash(eye.position,hit.point,false);
            CrawlerImpact(hit.point,hit.normal,2);
            if (progressSource.LastAutoSale>0) panel.ShowAutoSale(progressSource.LastAutoSale);
        }

        private void LateUpdate()
        {
            impact?.Tick(Time.time);
            if (panel) panel.AimedOre = null;
            if (skiff && !panel.Flying) skiff.SetActive(false);
            if (!playerCamera || (panel && (panel.BlocksInput || panel.Driving)) || Cursor.lockState != CursorLockMode.Locked)
            {
                cycle.Cancel();
                rig?.Hide();
                return;
            }
            if (panel && panel.Flying) { FlyMine(); return; }
            var keys = Keyboard.current;
            int slot = keys?.digit1Key.wasPressedThisFrame == true ? 0 :
                keys?.digit2Key.wasPressedThisFrame == true ? 1 : keys?.digit3Key.wasPressedThisFrame == true ? 2 :
                keys?.digit4Key.wasPressedThisFrame == true ? 3 : keys?.digit5Key.wasPressedThisFrame == true ? 4 :
                keys?.digit6Key.wasPressedThisFrame == true ? 5 : -1;
            var mouse = Mouse.current;
            var inventory = progressSource ? progressSource.Inventory : null;
            float speed = inventory?.SpeedFactor ?? 1;
            float scroll = mouse?.scroll.ReadValue().y ?? 0;
            if (panel && inventory != null)
            {
                if (slot < 0) inventory.CycleTool(scroll);
                else if (!inventory.SelectTool(slot)) panel.ShowLockedTool(slot);
                slot = inventory.SelectedSlot;
                scroll = 0;
            }
            bool hit = cycle.Tick(Time.time,mouse?.leftButton.isPressed == true,
                scroll,slot,cooldown,speed);
            rig.Pose(cycle,inventory?.Level(Upgrade.Head) ?? 0,speed,motor ? motor.GroundPace : 0);
            if (panel) panel.Equipped = cycle.Selected;
            if (panel || hit) Aim(hit);
        }

        private void Aim(bool strikeNow)
        {
            var eye = playerCamera.transform;
            var ray = new Ray(eye.position, eye.forward);
            float range=Mathf.Max(reach,cycle.Reach)+(progressSource ? progressSource.Inventory.ReachBonus : 0);
            bool blocked = Physics.Raycast(ray, out var hit, range);
            if (progressSource && progressSource.TryCrystal(ray, blocked ? hit.distance : range, out var ore))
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
            center += playerCamera.transform.forward * cycle.Advance;
            if (panel && panel.Guest)
            {
                panel.Session.Request(center,(int)cycle.Selected);
                return;
            }
            float radius = digRadius * cycle.Radius;
            float power = digStrength * cycle.Strength;
            if (!panel)
            {
                // Older prototype scenes have no station to empty a backpack.
                mountain.ApplyDig(new DigCommand(center, radius, power));
            }
            else
            {
                var bag = mountain.Inventory;
                int before = bag.Load;
                var result = mountain.Mine(new DigCommand(center, radius * bag.RadiusFactor,
                    power * bag.StrengthFactor));
                if (result == DestructibleMountain.StrikeResult.Full)
                {
                    panel.Notify(before==0 ? "Для такого удара улучши рюкзак" : "Не хватает места · сдай добычу на станции");
                    return;
                }
                panel.AimedOre = null;
                if (result != DestructibleMountain.StrikeResult.Hit) return;
                if (mountain.LastAutoSale > 0) panel.ShowAutoSale(mountain.LastAutoSale);
                else if (bag.Load > before) panel.ShowYield(bag.Load - before, mineral);
            }

            progressSource = mountain;
            int tier=cycle.Selected==HandTool.Resonator ? 3 : cycle.Selected==HandTool.Plasma ? 2 :
                cycle.Selected==HandTool.Corer ? 1 : 0;
            if (industry && tier>=2)
                industry.Trace(playerCamera.transform.TransformPoint(new Vector3(.16f,-.12f,.8f)),contact,tier==3);
            impact.Play(contact, normal, mineral, cycle.Selected,tier);
            if (motor) motor.Kick();
        }

        private void OnDisable()
        {
            cycle.Cancel();
            if (skiff) skiff.SetActive(false);
            rig?.Hide();
            if (panel) panel.AimedOre = null;
        }

        private void OnGUI()
        {
            if (Cursor.lockState != CursorLockMode.Locked || Event.current.type != EventType.Repaint) return;
            if (!panel || (!panel.Driving && !panel.AimedOre.HasValue))
                MiningPanel.DrawReticle();
            if (!progressSource || progressSource.InitialSamples <= 0) return;
            if (displayedSamples != progressSource.RemovedSamples)
            {
                displayedSamples = progressSource.RemovedSamples;
                double step = MountainDensity.Spacing;
                double amount = displayedSamples * step * step * step;
                double percent = 100.0 * displayedSamples / progressSource.InitialSamples;
                excavation = $"{amount:N0} м³";
                percentage = percent > 0 && percent < .00001 ? "<0,00001%" : $"{percent:F5}%";
            }
            if (readout == null)
                readout = new GUIStyle(GUI.skin.label) { padding = new RectOffset(), fontStyle = FontStyle.Bold };
            MiningPanel.DrawProgress(readout,excavation,percentage,(float)displayedSamples/progressSource.InitialSamples);
        }

        private void OnDestroy()
        {
            if (skiff) Destroy(skiff);
            if (hull) Destroy(hull);
            if (paint) Destroy(paint);
            rig?.Dispose();
            impact?.Dispose();
        }
    }
}
