using DestroyTheMountain.Mountain;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DestroyTheMountain.Player
{
    // After inventory input, before the walking controller. The player remains
    // the mountain observer and the camera stays on the same transform.
    [DefaultExecutionOrder(-50)]
    public sealed class DrillCrawler : MonoBehaviour
    {
        [SerializeField] private DestructibleMountain mountain;
        [SerializeField] private CharacterController drive;
        [SerializeField] private Transform rotor;
        [SerializeField] private Camera view;
        private CharacterController walker;
        private PrototypeFirstPersonController motor;
        private MiningPanel panel;
        private PrototypePickaxe pick;
        private AudioSource engine;
        private CrawlerCab cab;
        private CrawlerRunningGear gear;
        private IndustrialTools industry;
        private float steering, extension;
        public const float Stroke=1.41f;
        public const float TipReach=4.64f;
        public static readonly Vector3 Mount=new Vector3(0,1.25f,2.25f);
        [SerializeField] private bool hasSpindle;
        private bool lamps = true;
        private static readonly int Beam = Shader.PropertyToID("_DtmCrawlerForward");

        private Vector3 home, eyes;
        private Quaternion look;
        private float speed, fall, pitch, yaw, spin, nextCut;
        private bool restored;
        private float resetTime;
        private Transform Body => drive.transform;
        private MiningState Bag => mountain.Inventory;

        private void EngineSound(float load,float travel)
        {
            engine.pitch=.86f+load*.34f+travel*.018f;
            engine.volume=.17f+load*.21f+Mathf.Min(.075f,travel*.01f);
            if (!engine.isPlaying && engine.clip) engine.Play();
        }

        private void UpdateCab(float throttle=0, float turn=0, float dt=0)
        {
            if (cab)
            {
                var velocity = drive.velocity;
                velocity.y = 0;
                float metresPerSecond = dt > 0 ? velocity.magnitude : 0;
                float fill = (float)Bag.Load/Bag.Capacity(mountain.Balance);
                cab.Refresh(metresPerSecond,spin,fill,throttle,turn,dt > 0 ? dt : 1);
            }
            Vector3 axis = gear ? gear.Frame.forward : Body.forward;
            Shader.SetGlobalVector(Beam,new Vector4(axis.x,axis.y,axis.z,panel.Driving && lamps ? 1 : 0));
        }

        private void Awake()
        {
            panel = GetComponent<MiningPanel>();
            panel.HasGarage = true;
            walker = GetComponent<CharacterController>();
            motor = GetComponent<PrototypeFirstPersonController>();
            pick = GetComponent<PrototypePickaxe>();
            home = Body.position;
            cab = drive.GetComponent<CrawlerCab>();
            gear = drive.GetComponent<CrawlerRunningGear>();
            industry = GetComponent<IndustrialTools>();
            engine = Body.gameObject.AddComponent<AudioSource>();
            engine.clip = Resources.Load<AudioClip>("Audio/Crawler");
            engine.loop = true;
            engine.playOnAwake = false;
        }

        private void Update()
        {
            var net=panel.Session;
            if (net!=null && !panel.Driving)
            {
                Vector3 target=Bag.Parked ? Bag.ParkingPoint : home;
                float angle=Bag.Parked ? Bag.ParkingYaw : 0;
                float gap=Vector3.Distance(target,Body.position);
                float turn=Mathf.DeltaAngle(Body.eulerAngles.y,angle);
                if (gap>3 || net.Driver<0)
                {
                    if (gap>.02f || Mathf.Abs(turn)>.2f) Park(target,angle);
                }
                else if (Time.deltaTime>0 && net.Driver!=net.LocalId)
                {
                    float blend=1-Mathf.Exp(-22*Time.deltaTime);
                    Vector3 delta=(target-Body.position)*blend;
                    drive.enabled=false;
                    Body.SetPositionAndRotation(Body.position+delta,Quaternion.Euler(0,Body.eulerAngles.y+turn*blend,0));
                    drive.enabled=true;
                    if (gear) gear.Step(delta/Time.deltaTime,turn*blend/Time.deltaTime,Time.deltaTime);
                }
                if (net.Driver>=0 && net.Driver!=net.LocalId)
                {
                    var remote=net.Players[net.Driver];
                    engine.spatialBlend=1;
                    engine.minDistance=5;
                    engine.maxDistance=60;
                    engine.dopplerLevel=0;
                    EngineSound(remote.Cutting ? 1 : 0,0);
                    if (industry) industry.SetHead(remote.Module);
                    if (remote.Cutting) rotor.Rotate(0,0,-570*Time.deltaTime);
                    if (hasSpindle)
                    {
                        extension=Mathf.MoveTowards(extension,remote.Cutting && remote.Module==0 ? Stroke : 0,5*Time.deltaTime);
                        PositionHead();
                    }
                    panel.VehiclePrompt=Vector3.Distance(transform.position,target)<6 ?
                        $"За рулём игрок №{net.Driver+1}" : null;
                    return;
                }
            }
            if (!panel.Driving && engine.isPlaying) engine.Stop();
            if (!panel.Driving && extension>0) Retract();
            if (!restored)
            {
                restored = true;
                if (Bag.CrawlerReady && Bag.Parked) Park(Bag.ParkingPoint, Bag.ParkingYaw);
            }
            var keys = Keyboard.current;
            if (panel.BlocksInput || keys == null) { engine.Stop(); return; }
            if (panel.Driving)
            {
                if (keys.fKey.wasPressedThisFrame) { Exit(); return; }
                Drive(keys,Mouse.current);
                return;
            }

            bool granted=net!=null && net.SeatGranted;
            if (granted) net.SeatGranted=false;
            if (panel.Flying)
            {
                if (granted) net.Seat(false);
                panel.VehiclePrompt=null;
                return;
            }
            float distance = Vector3.Distance(transform.position,Body.position);
            bool near = distance < 4.8f;
            bool recall = !panel.Guest && distance > 6 && Vector3.Distance(transform.position,home) < 6;
            panel.VehiclePrompt = near ? Bag.CrawlerReady ? "[ F ]   Сесть в буровую" :
                "Купи буровую на станции · Техника" :
                recall ? "[ G ]   Вернуть буровую в гараж" : null;
            if (Cursor.lockState != CursorLockMode.Locked || !near)
            {
                if (granted) net.Seat(false);
                if (!recall || Cursor.lockState!=CursorLockMode.Locked) return;
            }
            if (recall && keys.gKey.wasPressedThisFrame)
            {
                if (Vector3.Distance(transform.position,home) < 2.5f)
                {
                    panel.Notify("Отойди от центра гаража");
                    return;
                }
                Park(home,0);
                Bag.Park(home,0);
            }
            if (!near || !Bag.CrawlerReady || (!granted && !keys.fKey.wasPressedThisFrame)) return;
            if (Physics.Linecast(view.transform.position,Body.position+Vector3.up*1.6f,out var obstruction)
                && obstruction.collider != drive)
            {
                if (granted) net.Seat(false);
                return;
            }
            if (net!=null && !granted)
            {
                if (net.Driver>=0) return;
                net.Seat(true);
                if (!net.Hosting) return;
            }
            eyes = view.transform.localPosition;
            look = view.transform.localRotation;
            motor.enabled = false;
            walker.enabled = false;
            panel.Driving = true;
            panel.VehiclePrompt = null;
            speed = fall = yaw = resetTime = steering = 0;
            pitch = 8;
            panel.HelpUntil = Time.unscaledTime+6;
            UpdateCab();
            Seat();
        }

        private void Park(Vector3 point, float angle)
        {
            if (gear) gear.ResetPose();
            Retract();
            steering=0;
            drive.enabled = false;
            Body.SetPositionAndRotation(point,Quaternion.Euler(0,angle,0));
            drive.enabled = true;
        }

        private void Seat()
        {
            Transform seat=gear ? gear.Frame : Body;
            transform.SetPositionAndRotation(seat.position,seat.rotation);
            view.transform.localPosition = new Vector3(0,2.68f,-.32f);
            view.transform.localRotation = Quaternion.Euler(pitch,yaw,0);
        }

        private void Drive(Keyboard keys, Mouse mouse)
        {
            if (keys.escapeKey.wasPressedThisFrame) Cursor.lockState = CursorLockMode.None;
            if (Cursor.lockState != CursorLockMode.Locked)
            {
                if (mouse?.leftButton.wasPressedThisFrame == true) Cursor.lockState = CursorLockMode.Locked;
                engine.Stop();
                return;
            }
            if (keys.lKey.wasPressedThisFrame)
            {
                lamps = !lamps;
                panel.Notify(lamps ? "Фары включены" : "Фары выключены");
            }
            if (keys.hKey.isPressed) panel.HelpUntil = Time.unscaledTime+.25f;
            float dt = Time.deltaTime;
            resetTime = keys.gKey.isPressed ? resetTime + dt : 0;
            panel.RecallFraction = resetTime*.5f;
            if (resetTime >= 2)
            {
                Park(home,0);
                Bag.Park(home,0);
                speed = fall = spin = panel.RecallFraction = 0;
                UpdateCab();
                resetTime = 0;
                Seat();
                panel.Notify("Буровая возвращена в гараж");
                return;
            }
            float throttle = (keys.wKey.isPressed ? 1 : 0) - (keys.sKey.isPressed ? 1 : 0);
            float turn = (keys.dKey.isPressed ? 1 : 0) - (keys.aKey.isPressed ? 1 : 0);
            Vector2 delta = mouse?.delta.ReadValue() ?? Vector2.zero;
            float sensitivity=motor.Sensitivity*.05f;
            yaw = Mathf.Clamp(yaw + delta.x*sensitivity,-79,79);
            pitch = Mathf.Clamp(pitch - delta.y*sensitivity,-24,36);
            if (industry) industry.Select(keys);
            bool drilling = mouse?.leftButton.isPressed == true;
            spin = Mathf.MoveTowards(spin,drilling ? 1 : 0,dt*3);
            rotor.Rotate(0,0,-spin*570*dt);
            bool brake=keys.spaceKey.isPressed;
            float target=brake ? 0 : throttle*(drilling ? 5 : 9);
            float acceleration=brake ? 26 : speed*target<0 ? 17 : throttle==0 ? 10 : 8;
            speed=Mathf.MoveTowards(speed,target,acceleration*dt);
            steering=Mathf.MoveTowards(steering,turn,dt*5);
            float yawRate=steering*(64-2.5f*Mathf.Abs(speed));
            Body.Rotate(0,yawRate*dt,0);
            fall = drive.isGrounded ? -2 : Mathf.Max(-35,fall+Physics.gravity.y*dt);
            drive.Move((Body.forward*speed+Vector3.up*fall)*dt);
            if (gear) gear.Step(drive.velocity,yawRate,dt);
            if (Body.position.y < -10 || Mathf.Abs(Body.position.x) > 560 || Mathf.Abs(Body.position.z) > 560)
                Park(home,0);
            Seat();
            Bag.Park(Body.position,Body.eulerAngles.y);
            engine.spatialBlend=0;
            EngineSound(spin,Mathf.Abs(speed));
            if (industry) industry.Operate(drilling);
            bool cutting=drilling && (!industry || industry.Mechanical);
            if (hasSpindle)
            {
                float targetStroke=cutting && Time.time>=nextCut ? Stroke : 0;
                extension=Mathf.MoveTowards(extension,targetStroke,dt*(targetStroke>0 ? 3.8f : 7));
                PositionHead();
            }
            if (cutting && spin >= .5f && Time.time >= nextCut) Cut();
            UpdateCab(throttle,turn,dt);
        }

        private void PositionHead()
        {
            rotor.localPosition=Mount+new Vector3(0,0,extension);
            panel.Stroke=extension/Stroke;
        }

        private void Retract()
        {
            extension=0;
            if (hasSpindle) PositionHead();
        }

        private void Cut()
        {
            Transform frame=gear ? gear.Frame : Body;
            Vector3 axis=frame.forward;
            Vector3 origin=frame.TransformPoint(new Vector3(0,1.25f,0));
            // Approximate the taper with three sweeps. Stop each sphere's
            // leading surface at the corresponding station on the actual bit.
            bool Contact(float reach,float radius,out RaycastHit contact) =>
                Physics.SphereCast(origin,radius,axis,out contact,reach+extension-radius) &&
                contact.collider.GetComponentInParent<DestructibleMountain>()==mountain;
            if (!Contact(TipReach,.08f,out var hit) && !Contact(3.55f,.5f,out hit) &&
                !Contact(2.85f,.92f,out hit)) return;
            int level=Bag.MachineLevel(Machine.Cutter);
            nextCut = Time.time + .22f/MiningState.Rate(level);
            var center = hit.point + axis*1.5f;
            if (panel.Guest)
            {
                panel.Session.Pulse(0,hit.point,axis);
                return;
            }
            if (mountain.Mine(new DigCommand(center,MiningState.Radius(Machine.Cutter,level),16+3*level)) != DestructibleMountain.StrikeResult.Hit) return;
            pick.CrawlerImpact(hit.point,hit.normal);
            if (mountain.LastAutoSale > 0) panel.ShowAutoSale(mountain.LastAutoSale);
        }

        private void Exit()
        {
            // Search both shoulders and the rear, including a floor and headroom test.
            for (int i=0;i<3;i++)
            {
                Vector3 side = i==2 ? -Body.forward : i==0 ? Body.right : -Body.right;
                Vector3 start = Body.position+Vector3.up*1.5f;
                Vector3 end = start+side*2.7f;
                if (Physics.Linecast(start,end) || !Physics.Raycast(end,Vector3.down,out var floor,3.8f)
                    || floor.normal.y < .7f) continue;
                Vector3 feet = floor.point+Vector3.up*.08f;
                if (Physics.CheckCapsule(feet+Vector3.up*.42f,feet+Vector3.up*1.38f,.41f)) continue;
                transform.SetPositionAndRotation(feet,Body.rotation);
                view.transform.localPosition = eyes;
                view.transform.localRotation = look;
                engine.Stop();
                Retract();
                panel.Session?.Seat(false);
                panel.Driving = false;
                spin = panel.RecallFraction = 0;
                UpdateCab();
                walker.enabled = true;
                motor.enabled = true;
                return;
            }
            panel.Notify("Нет места для выхода · отъедь от стены");
        }

        internal void RestoreLocalRig()
        {
            if (panel.Driving)
            {
                view.transform.localPosition=eyes;
                view.transform.localRotation=look;
                panel.Driving=false;
                motor.enabled=true;
                engine.Stop();
                spin=panel.RecallFraction=0;
            }
            panel.Flying=false;
            Park(Bag.Parked ? Bag.ParkingPoint : home,Bag.Parked ? Bag.ParkingYaw : 0);
            if (industry) industry.SetHead(0);
        }

        private void OnDisable()
        {
            if (engine) engine.Stop();
            Shader.SetGlobalVector(Beam,Vector4.zero);
        }
    }
}
