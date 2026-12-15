using DestroyTheMountain.Player;
using UnityEngine;

namespace DestroyTheMountain.Coop
{
    internal sealed class RemoteMiner
    {
        private readonly GameObject root=new GameObject("LAN miner");
        private readonly ToolGeometry shape=new ToolGeometry();
        private readonly Material paint=new Material(Shader.Find("Mountain/Valley"));
        private readonly Transform head, left, right, bootL, bootR;
        private readonly Transform[] tools=new Transform[6];
        private float phase, stride, swing;
        private int equipped=-1, pickLevel=-1;
        private VoiceSpeaker speaker;
        private Transform platform;
        internal void Mix(Vector3 listener,float volume,bool cave) =>
            speaker?.Mix(listener,head.position,volume,cave);
        internal void Hear(byte[] packet)
        {
            speaker ??= new VoiceSpeaker(head.gameObject);
            speaker.Push(packet);
        }
        private bool placed;

        internal RemoteMiner()
        {
            Attach(root.transform,shape.Miner(0),Vector3.zero);
            head=Attach(root.transform,shape.Miner(1),Vector3.up*1.48f);
            left=Attach(root.transform,shape.Miner(2),new Vector3(-.313f,1.15f,0));
            right=Attach(root.transform,shape.Miner(2),new Vector3(.313f,1.15f,0));
            bootL=Attach(root.transform,shape.Miner(3),new Vector3(-.128f,.69f,0));
            bootR=Attach(root.transform,shape.Miner(3),new Vector3(.128f,.69f,0));
        }

        private Transform Attach(Transform parent,Mesh mesh,Vector3 position)
        {
            var part=new GameObject(mesh.name);
            part.transform.SetParent(parent,false);
            part.transform.localPosition=position;
            part.AddComponent<MeshFilter>().sharedMesh=mesh;
            part.AddComponent<MeshRenderer>().sharedMaterial=paint;
            return part.transform;
        }

        internal void Strike() => swing=1;

        internal void Draw(MinerPose link,Vector3 localEye,int level)
        {
            if (link.Flying && !platform) platform=Attach(root.transform,shape.Skiff(),Vector3.zero);
            if (platform) platform.gameObject.SetActive(link.Flying);
            var body=root.transform;
            float dt=Time.unscaledDeltaTime;
            float t=1-Mathf.Exp(-19*dt);
            float distance=Vector3.Distance(body.position,link.Position);
            if (!placed || distance>5)
            {
                body.position=link.Position;
                placed=true;
                distance=0;
            }
            root.SetActive(Vector3.Distance(link.Position+Vector3.up*1.5f,localEye)>.8f);
            body.position=Vector3.Lerp(body.position,link.Position,t);
            body.rotation=Quaternion.Slerp(body.rotation,Quaternion.Euler(0,link.Yaw,0),t);
            head.localRotation=Quaternion.Slerp(head.localRotation,
                Quaternion.Euler(Mathf.Clamp(Mathf.DeltaAngle(0,link.Pitch),-52,52),0,0),t);
            if (link.Slot==0 && tools[0] && pickLevel!=level)
            {
                var filter=tools[0].GetComponent<MeshFilter>();
                Object.Destroy(filter.sharedMesh);
                filter.sharedMesh=shape.Build(HandTool.Pick,false,level,false);
                pickLevel=level;
            }
            if (equipped!=link.Slot)
            {
                if (equipped>=0) tools[equipped].gameObject.SetActive(false);
                equipped=link.Slot;
                if (!tools[equipped])
                {
                    var id=(HandTool)equipped;
                    if (equipped==0) pickLevel=level;
                    var grip=Attach(right,shape.Build(id,level:level,handheldView:false),new Vector3(0,-.415f,.21f));
                    if (equipped>0) Attach(grip,shape.Build(id,true,handheldView:false),new Vector3(0,.065f,.355f));
                    grip.localRotation=equipped==0 ? Quaternion.Euler(22,35,0) : Quaternion.Euler(33,0,0);
                    tools[equipped]=grip;
                }
                tools[equipped].gameObject.SetActive(true);
            }
            tools[equipped].gameObject.SetActive(!link.Flying);
            stride=Mathf.Lerp(stride,Mathf.Clamp01(distance*3),t);
            phase+=dt*10*stride;
            float step=Mathf.Sin(phase)*stride*29;
            bootL.localRotation=Quaternion.Euler(step,0,0);
            bootR.localRotation=Quaternion.Euler(-step,0,0);
            left.localRotation=Quaternion.Euler(-step,0,0);
            swing=Mathf.Max(0,swing-dt*4);
            right.localRotation=Quaternion.Euler(-33+step*.3f-47*Mathf.Sin(swing*Mathf.PI),0,0);
        }

        internal void Destroy()
        {
            speaker?.Destroy();
            foreach (var part in root.GetComponentsInChildren<MeshFilter>(true))
                Object.Destroy(part.sharedMesh);
            Object.Destroy(paint);
            Object.Destroy(root);
        }
    }
}
