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
        private int displayedSamples;
        private string excavation;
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
            motor = GetComponent<PrototypeFirstPersonController>();
            panel = GetComponent<MiningPanel>();
        }

        private void LateUpdate()
        {
            if (panel) panel.AimedOre = null;
            if (!playerCamera || (panel && panel.BlocksInput) || Cursor.lockState != CursorLockMode.Locked)
            {
                cycle.Cancel();
                rig?.Hide();
                return;
            }
            var keys = Keyboard.current;
            int slot = keys?.digit1Key.wasPressedThisFrame == true ? 0 :
                keys?.digit2Key.wasPressedThisFrame == true ? 1 : keys?.digit3Key.wasPressedThisFrame == true ? 2 : -1;
            var mouse = Mouse.current;
            var inventory = progressSource ? progressSource.Inventory : null;
            float speed = inventory?.SpeedFactor ?? 1;
            bool hit = cycle.Tick(Time.time,mouse?.leftButton.isPressed == true,
                mouse?.scroll.ReadValue().y ?? 0,slot,cooldown,speed);
            rig.Pose(cycle,inventory?.Level(Upgrade.Head) ?? 0,speed);
            if (panel) panel.Equipped = cycle.Selected;
            if (panel || hit) Aim(hit);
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
            center += playerCamera.transform.forward * cycle.Advance;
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
                    panel.Notify("Не хватает места · сдайте добычу на станции");
                    return;
                }
                panel.AimedOre = null;
                if (result != DestructibleMountain.StrikeResult.Hit) return;
                if (bag.Load > before) panel.ShowYield(bag.Load - before, mineral);
            }

            progressSource = mountain;
            impact.Play(contact, normal, mineral, cycle.Selected);
            if (motor) motor.Kick();
        }

        private void OnDisable()
        {
            cycle.Cancel();
            rig?.Hide();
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
            float width = Mathf.Min(336f, Screen.width * .33f);
            readout.fontSize = (int)(16 * width / 336);
            var stats = new Rect(18, Screen.height - 61, width, 40);
            GUI.color = new Color(.035f, .07f, .085f, .78f);
            GUI.DrawTexture(stats, Texture2D.whiteTexture);
            GUI.color = previous;
            GUI.Label(stats, excavation, readout);
        }

        private void OnDestroy()
        {
            rig?.Dispose();
            impact?.Dispose();
        }
    }
}
