using UnityEngine;
using UnityEngine.Rendering;

namespace DestroyTheMountain.Player
{
    internal sealed class ToolRig
    {
        private readonly ToolGeometry geometry = new ToolGeometry();
        private readonly Transform[] bodies = new Transform[Mountain.MiningState.ToolCount];
        private readonly Transform[] bits = new Transform[Mountain.MiningState.ToolCount];
        private readonly Material material;
        private readonly Transform root;
        private readonly AudioSource motor, swing;
        private readonly AudioClip breaker, auger;
        private readonly bool custom;
        private int current = -1, level;
        private float spin, drive, sway, gait, step;
        private int outfit=-1;

        public ToolRig(Transform camera, GameObject prefab)
        {
            root = new GameObject("Hand tools").transform;
            root.SetParent(camera,false);
            material = new Material(Resources.Load<Shader>("HandTools"));
            custom = prefab != null;
            for (int i=0;i<bodies.Length;i++)
            {
                var body = new GameObject(((HandTool)i).ToString()).transform;
                body.SetParent(root,false);
                bodies[i] = body;
                if (custom && i==0)
                {
                    var model = Object.Instantiate(prefab,body,false);
                    foreach(var col in model.GetComponentsInChildren<Collider>()) col.enabled = false;
                    foreach(var r in model.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
                }
                else Attach(body,geometry.Build((HandTool)i));
                if (i>0)
                {
                    var bit = new GameObject("Moving bit").transform;
                    bit.SetParent(body,false);
                    bits[i] = bit;
                    Attach(bit,geometry.Build((HandTool)i,true));
                }
                body.gameObject.SetActive(false);
            }
            swing = root.gameObject.AddComponent<AudioSource>();
            swing.playOnAwake = false;
            swing.clip = Resources.Load<AudioClip>("Tools/Swing");
            swing.volume = .43f;
            motor = root.gameObject.AddComponent<AudioSource>();
            motor.playOnAwake = false;
            motor.loop = true;
            breaker = Resources.Load<AudioClip>("Tools/Breaker");
            auger = Resources.Load<AudioClip>("Tools/Auger");
        }

        private void Attach(Transform part, Mesh mesh)
        {
            part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = part.gameObject.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.sharedMaterial = material;
        }

        public void Pose(ToolCycle cycle, int head, float speed,float pace)
        {
            int id = (int)cycle.Selected;
            if (outfit!=Workwear.Selected)
            {
                outfit=Workwear.Selected;
                Workwear.Apply(material,outfit);
            }
            if (!root.gameObject.activeSelf) root.gameObject.SetActive(true);
            if (current != id)
            {
                if (current >= 0) bodies[current].gameObject.SetActive(false);
                current = id;
                bodies[id].gameObject.SetActive(true);
                motor.Stop();
                motor.clip = id==1 ? breaker : auger;
                drive = 0;
            }
            if (!custom && id==0 && level!=head)
            {
                var filter=bodies[0].GetComponent<MeshFilter>();
                Object.Destroy(filter.sharedMesh);
                filter.sharedMesh=geometry.Build(HandTool.Pick,false,head);
                level=head;
            }

            var body = bodies[id];
            float t=cycle.Phase;
            float breathe = Mathf.Sin(Time.time*2.35f)*.003f;
            sway=Mathf.Lerp(sway,Mathf.Sin(Time.time*1.63f)*.0035f,Time.deltaTime*6);
            gait=Mathf.Lerp(gait,pace*(cycle.Running ? .32f : 1),Time.deltaTime*9);
            step=(step+Time.deltaTime*(5+6*gait))%(Mathf.PI*2);
            root.localPosition=new Vector3(sway+.012f*gait*Mathf.Sin(step),
                breathe-cycle.Lower*.72f+.007f*gait*Mathf.Cos(step*2),0);
            root.localRotation=Quaternion.Euler(0,0,-13*cycle.Lower+sway*120);
            if (id==0)
            {
                if (cycle.Started && swing.clip) swing.Play();
                float stroke=t<.25f ? Mathf.SmoothStep(0,-.29f,t/.25f) : t<.55f ?
                    Mathf.SmoothStep(-.29f,1,(t-.25f)/.30f) : Mathf.SmoothStep(1,0,(t-.55f)/.45f);
                float lift = stroke < 0 ? -.21f*stroke : .047f*Mathf.Sin(Mathf.PI*stroke);
                body.localPosition=custom ? new Vector3(.32f,-.25f,.76f)+new Vector3(-.10f,.036f,.105f)*stroke
                    : new Vector3(.30f-.17f*stroke,-.192f+lift+.001f*stroke,.535f+.165f*stroke);
                body.localRotation=custom ? Quaternion.Euler(-12+36*stroke,-65+57*stroke,-22+22*stroke)
                    : Quaternion.Euler(18+7*stroke,-23+63*stroke,-5+stroke);
                return;
            }

            drive=Mathf.MoveTowards(drive,cycle.Running ? 1 : 0,Time.deltaTime*6);
            motor.volume=drive*(id==1 ? .42f : .36f);
            motor.pitch=.84f+.16f*drive+.12f*(speed-1);
            if (cycle.Running && !motor.isPlaying && motor.clip) motor.Play();
            if (drive<=0 && motor.isPlaying) motor.Stop();
            float kick=id==1 ? (1-t)*(1-t) : 0;
            float shake=Mathf.Sin(Time.time*127)*drive;
            body.localPosition=new Vector3(.348f,-.216f+shake*.002f,.535f+drive*.023f-kick*.032f);
            body.localRotation=Quaternion.Euler(-7+shake*.32f-3*kick,-27,-6+shake*.44f);
            bits[id].localPosition=new Vector3(0,.065f,.355f+kick*.069f);
            if(id>=2)
            {
                spin=(spin+Time.deltaTime*(id==2 ? 970 : id==3 ? 680 : 250)*drive*speed)%360;
                bits[id].localRotation=Quaternion.Euler(0,0,spin);
            }
        }

        public void Hide()
        {
            if (!root.gameObject.activeSelf) return;
            motor.Stop();
            swing.Stop();
            drive=0;
            root.gameObject.SetActive(false);
        }

        public void Dispose()
        {
            foreach(var body in bodies)
                if (body && (!custom || body!=bodies[0])) Object.Destroy(body.GetComponent<MeshFilter>().sharedMesh);
            foreach(var bit in bits) if(bit) Object.Destroy(bit.GetComponent<MeshFilter>().sharedMesh);
            if (root) Object.Destroy(root.gameObject);
            Object.Destroy(material);
        }
    }
}
