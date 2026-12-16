using DestroyTheMountain.Mountain;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DestroyTheMountain.Player
{
    // The chassis and both tunnel moles use the same validated mining transaction.
    public sealed class IndustrialTools : MonoBehaviour
    {
        [SerializeField] private Transform rotor, laser, array;
        [SerializeField] private Transform[] moles;
        [SerializeField] private DestructibleMountain mountain;
        [SerializeField] private Camera view;
        private MiningPanel panel;
        private PrototypePickaxe effects;
        private readonly LineRenderer[] beams=new LineRenderer[Coop.LanSession.Limit];
        private readonly float[] beamEnds=new float[Coop.LanSession.Limit];
        private int nextBeam;
        private Material lightMaterial;
        private float nextPulse, period, nextJob;
        private int mode;
        private readonly float[] nextStep = new float[2];
        public bool Mechanical => mode==0;

        public static int Available(int removed, int total)
        {
            if (total<=0) return 0;
            return removed*100L>=total ? 2 : removed*1000L>=total ? 1 : 0;
        }

        private void Awake()
        {
            panel=GetComponent<MiningPanel>();
            effects=GetComponent<PrototypePickaxe>();
            panel.Industry=true;
            lightMaterial=new Material(Resources.Load<Shader>("ExcavationBeam"));
            for (int i=0;i<beams.Length;i++)
            {
                var beam=new GameObject("Excavation beam").AddComponent<LineRenderer>();
                beam.transform.SetParent(transform,false);
                beam.useWorldSpace=true;
                beam.positionCount=2;
                beam.enabled=false;
                beam.sharedMaterial=lightMaterial;
                beams[i]=beam;
            }
        }

        public void Select(Keyboard keys)
        {
            int slot=keys.digit1Key.wasPressedThisFrame ? 0 : keys.digit2Key.wasPressedThisFrame ? 1 :
                keys.digit3Key.wasPressedThisFrame ? 2 : -1;
            if (slot<0 || slot==mode) return;
            if (slot>Available(mountain.RemovedSamples,mountain.InitialSamples))
            {
                panel.Notify(slot==1 ? "Лазер откроется на 0,1% горы" : "Аннигилятор откроется на 1% горы");
                return;
            }
            SetHead(slot);
        }

        internal void SetHead(int slot)
        {
            if (slot==mode) return;
            mode=slot;
            panel.Module=mode;
            rotor.gameObject.SetActive(mode==0);
            laser.gameObject.SetActive(mode==1);
            array.gameObject.SetActive(mode==2);
        }

        public void Operate(bool held)
        {
            panel.Charge=period>0 ? Mathf.Clamp01(1-(nextPulse-Time.time)/period) : 1;
            if (Mechanical) return;
            bool heavy=mode==2;
            Transform head=heavy ? array : laser;
            head.Rotate(0,0,(held ? 190 : 20)*Time.deltaTime);
            var ray=new Ray(view.transform.position,view.transform.forward);
            // Stay inside the collider neighbourhood. Ignore the cab by starting inside its capsule.
            if (!held || Time.time<nextPulse || !Physics.Raycast(ray,out var hit,32) ||
                hit.collider.GetComponentInParent<DestructibleMountain>()!=mountain) return;
            int level=mountain.Inventory.MachineLevel((Machine)mode);
            float radius=MiningState.Radius((Machine)mode,level);
            var center=hit.point+ray.direction*(radius*.34f);
            if (panel.Guest) panel.Session.Pulse(mode,hit.point,ray.direction);
            else if (mountain.Mine(new DigCommand(center,radius,radius*1.7f))!=DestructibleMountain.StrikeResult.Hit)
                return;
            period=Mathf.Max(.1f,heavy ? mountain.Balance.arrayPeriod : mountain.Balance.laserPeriod)/MiningState.Rate(level);
            nextPulse=Time.time+period;
            panel.Charge=0;
            if (!panel.Guest) panel.Session?.Flash(head.position,hit.point,heavy);
            Trace(head.position+head.forward*1.76f,hit.point,heavy);
            if (!panel.Guest) Impact(hit.point,hit.normal,heavy ? 3 : 2);
        }

        internal void Trace(Vector3 start,Vector3 end,bool heavy)
        {
            int index=nextBeam;
            nextBeam=(index+1)%beams.Length;
            var beam=beams[index];
            beam.startColor=beam.endColor=heavy ? new Color(.83f,.22f,1) : new Color(.09f,.95f,1);
            beam.startWidth=heavy ? .65f : .18f;
            beam.endWidth=heavy ? 2.8f : .54f;
            beam.SetPosition(0,start);
            beam.SetPosition(1,end);
            beamEnds[index]=Time.time+(heavy ? .26f : .15f);
            beam.enabled=true;
        }

        private void Impact(Vector3 point,Vector3 normal,int tier)
        {
            if (Vector3.Distance(point,view.transform.position)<42)
                effects.CrawlerImpact(point,normal,tier);
            if (mountain.LastAutoSale>0) panel.ShowAutoSale(mountain.LastAutoSale);
        }

        private void Update()
        {
            for (int i=0;i<beams.Length;i++)
                if (beams[i].enabled && (Time.time>=beamEnds[i] || panel.BlocksInput)) beams[i].enabled=false;
            if (!mountain.Inventory.CrawlerReady)
            {
                foreach (var pod in moles)
                    if (pod.gameObject.activeSelf) pod.gameObject.SetActive(false);
                panel.ActiveBores=0;
                return;
            }
            if (panel.BlocksInput || Cursor.lockState!=CursorLockMode.Locked) return;
            if (!panel.Driving && Keyboard.current?.qKey.wasPressedThisFrame==true) Launch();
            var bag=mountain.Inventory;
            int active=0, level=bag.MachineLevel(Machine.Bores);
            for (int i=0;i<nextStep.Length;i++)
            {
                var job=bag.Bore(i);
                if (job.Remaining==0)
                {
                    if (moles[i].gameObject.activeSelf) moles[i].gameObject.SetActive(false);
                    continue;
                }
                Transform mole=moles[i];
                Vector3 target=job.Point-job.Direction*2.7f;
                if (!mole.gameObject.activeSelf || Vector3.Distance(mole.position,target)>12)
                {
                    mole.SetPositionAndRotation(target,Quaternion.LookRotation(job.Direction));
                    mole.gameObject.SetActive(true);
                    nextStep[i]=Time.time+.45f;
                }
                mole.Rotate(0,0,245*Time.deltaTime);
                mole.position=Vector3.MoveTowards(mole.position,target,8*Time.deltaTime);
                // Leave a gap for collider updates, including after a heavy beam pulse.
                if (!panel.Guest && Time.time>=nextStep[i] && Time.time>=nextJob && !mountain.RebuildPending)
                {
                    nextJob=Time.time+.2f;
                    nextStep[i]=Time.time+MiningState.BorePeriod(level);
                    bool hit=mountain.Mine(new DigCommand(job.Point,MiningState.Radius(Machine.Bores,level),9+level),MiningState.Bores)==
                        DestructibleMountain.StrikeResult.Hit;
                    if (hit) Impact(job.Point,-job.Direction,1);
                    bag.StepBore(i,hit);
                    if (bag.Bore(i).Remaining==0)
                    {
                        mole.gameObject.SetActive(false);
                        panel.Notify($"Автобур {i+1} завершил работу");
                        continue;
                    }
                }
                active++;
            }
            panel.ActiveBores=active;
        }

        private void Launch()
        {
            var bag=mountain.Inventory;
            int index=bag.Bore(0).Remaining==0 ? 0 : bag.Bore(1).Remaining==0 ? 1 : -1;
            if (index<0) { panel.Notify("Обе установки заняты"); return; }
            var ray=new Ray(view.transform.position,view.transform.forward);
            int reach=panel.Flying ? 32 : 18;
            if (!Physics.Raycast(ray,out var hit,reach) ||
                hit.collider.GetComponentInParent<DestructibleMountain>()!=mountain ||
                (!panel.Guest && !bag.LaunchBore(index,hit.point+ray.direction*1.6f,ray.direction)))
            {
                panel.Notify($"Наведи на породу в пределах {reach} м");
                return;
            }
            if (panel.Guest)
            {
                panel.Session.Launch(hit.point+ray.direction*1.6f,ray.direction);
                return;
            }
            panel.Notify($"Автобур {index+1} запущен · {bag.BoreSteps} шагов");
        }

        private void OnDestroy() { if (lightMaterial) Destroy(lightMaterial); }
    }
}
