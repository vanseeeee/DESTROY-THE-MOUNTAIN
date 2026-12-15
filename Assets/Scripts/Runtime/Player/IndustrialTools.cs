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
        private LineRenderer beam;
        private Material lightMaterial;
        private float beamEnd, nextPulse, period, nextJob;
        private int mode;
        private readonly Bore[] jobs = { new Bore(), new Bore() };
        public bool Mechanical => mode==0;

        private sealed class Bore
        {
            public Vector3 point, direction;
            public float next;
            public int remaining, misses;
        }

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
            beam=new GameObject("Excavation beam").AddComponent<LineRenderer>();
            beam.transform.SetParent(transform,false);
            beam.useWorldSpace=true;
            beam.positionCount=2;
            beam.enabled=false;
            lightMaterial=new Material(Resources.Load<Shader>("ExcavationBeam"));
            beam.sharedMaterial=lightMaterial;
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
            mode=slot;
            panel.Module=mode;
            rotor.gameObject.SetActive(mode==0);
            laser.gameObject.SetActive(mode==1);
            array.gameObject.SetActive(mode==2);
            beam.enabled=false;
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
            float radius=heavy ? 26 : 13;
            var center=hit.point+ray.direction*(radius*.34f);
            if (mountain.Mine(new DigCommand(center,radius,heavy ? 44 : 22))!=DestructibleMountain.StrikeResult.Hit)
                return;
            period=heavy ? 1.65f : .32f;
            nextPulse=Time.time+period;
            panel.Charge=0;
            Trace(head.position+head.forward*1.76f,hit.point,heavy);
            Impact(hit.point,hit.normal,heavy ? 3 : 2);
        }

        internal void Trace(Vector3 start,Vector3 end,bool heavy)
        {
            beam.startColor=beam.endColor=heavy ? new Color(.83f,.22f,1) : new Color(.09f,.95f,1);
            beam.startWidth=heavy ? .65f : .18f;
            beam.endWidth=heavy ? 2.8f : .54f;
            beam.SetPosition(0,start);
            beam.SetPosition(1,end);
            beamEnd=Time.time+(heavy ? .26f : .15f);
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
            if (beam.enabled && (Time.time>=beamEnd || panel.BlocksInput)) beam.enabled=false;
            if (panel.Session!=null || panel.BlocksInput || Cursor.lockState!=CursorLockMode.Locked || !mountain.Inventory.CrawlerReady) return;
            if (!panel.Driving && !panel.Flying && Keyboard.current?.qKey.wasPressedThisFrame==true) Launch();
            int active=0;
            for (int i=0;i<jobs.Length;i++)
            {
                var job=jobs[i];
                if (job.remaining<=0) continue;
                Transform mole=moles[i];
                mole.Rotate(0,0,245*Time.deltaTime);
                mole.position=Vector3.MoveTowards(mole.position,job.point-job.direction*2.7f,6*Time.deltaTime);
                // Stagger expensive rebuilds. No catch-up bursts after a slow frame.
                if (Time.time>=job.next && Time.time>=nextJob)
                {
                    nextJob=Time.time+.2f;
                    job.next=Time.time+.85f;
                    if (mountain.Mine(new DigCommand(job.point,4.7f,9))==DestructibleMountain.StrikeResult.Hit)
                    {
                        Impact(job.point,-job.direction,1);
                        job.misses=0;
                    }
                    else job.misses++;
                    job.point+=job.direction*3.6f;
                    if (--job.remaining==0 || job.misses>=3)
                    {
                        job.remaining=0;
                        mole.gameObject.SetActive(false);
                        continue;
                    }
                }
                active++;
            }
            panel.ActiveBores=active;
        }

        private void Launch()
        {
            int index=jobs[0].remaining==0 ? 0 : jobs[1].remaining==0 ? 1 : -1;
            if (index<0) { panel.Notify("Обе установки заняты"); return; }
            var ray=new Ray(view.transform.position,view.transform.forward);
            if (!Physics.Raycast(ray,out var hit,18) ||
                hit.collider.GetComponentInParent<DestructibleMountain>()!=mountain)
            {
                panel.Notify("Наведи на породу в пределах 18 м");
                return;
            }
            var job=jobs[index];
            job.direction=ray.direction;
            job.point=hit.point+job.direction*1.6f;
            job.next=Time.time+.45f;
            job.remaining=16;
            job.misses=0;
            moles[index].SetPositionAndRotation(hit.point-job.direction*1.1f,Quaternion.LookRotation(job.direction));
            moles[index].gameObject.SetActive(true);
            panel.Notify($"Автобур {index+1} запущен");
        }

        private void OnDestroy() { if (lightMaterial) Destroy(lightMaterial); }
    }
}
