using UnityEngine;
using Part=DestroyTheMountain.Player.ToolGeometry.DeliveryPart;

namespace DestroyTheMountain.Player
{
    // One local performance per viewer. The truck never enters the physics world.
    internal sealed class LastDelivery
    {
        private readonly GameObject stage=new GameObject("One more order");
        private readonly Material paint=new Material(Shader.Find("Mountain/Valley"));
        private readonly Mesh[] meshes=new Mesh[(int)Part.Ram+1];
        private readonly Transform truck,bed,load,pile,ram;
        private readonly Transform[] axles=new Transform[3], stones=new Transform[32];
        private readonly AudioSource motor,gravel;
        private readonly Camera camera;
        private readonly Quaternion rotation;
        private readonly Vector3 position;
        private readonly float fov;
        private bool tipped;
        internal float TimeInShot { get; private set; }
        internal const float End=10.6f;
        internal bool Results => TimeInShot>=End;

        internal LastDelivery(Camera view,Vector3 center)
        {
            camera=view;
            rotation=view.transform.localRotation;
            position=view.transform.localPosition;
            fov=view.fieldOfView;
            stage.transform.position=center;
            var builder=new ToolGeometry();
            for(int i=0;i<meshes.Length;i++) meshes[i]=builder.Delivery((Part)i);
            truck=PartAt(Part.Cab,stage.transform,Vector3.zero);
            bed=PartAt(Part.Tipper,truck,new Vector3(-2.87f,1.51f,0));
            ram=PartAt(Part.Ram,truck,new Vector3(-.32f,1.26f,0));
            load=PartAt(Part.Load,bed,Vector3.right*1.67f);
            for(int i=0;i<3;i++)
                axles[i]=PartAt(Part.Axle,truck,new Vector3(i==0 ? -2.02f : i==1 ? -.56f : 2.13f,.592f,0));
            pile=PartAt(Part.Heap,stage.transform,new Vector3(-2.65f,0,0));
            for(int i=0;i<stones.Length;i++) stones[i]=PartAt(Part.Clod,stage.transform,Vector3.zero);
            motor=Sound("Audio/Crawler",true);
            gravel=Sound("Tools/Fracture",false);
            if (motor.clip) motor.Play();
            Tick(0);
        }

        private AudioSource Sound(string path,bool loop)
        {
            var source=stage.AddComponent<AudioSource>();
            source.ignoreListenerPause=true;
            source.playOnAwake=false;
            source.loop=loop;
            source.clip=Resources.Load<AudioClip>(path);
            return source;
        }

        private Transform PartAt(Part part,Transform parent,Vector3 point)
        {
            var item=new GameObject(part.ToString());
            item.transform.SetParent(parent,false);
            item.transform.localPosition=point;
            item.AddComponent<MeshFilter>().sharedMesh=meshes[(int)part];
            item.AddComponent<MeshRenderer>().sharedMaterial=paint;
            return item.transform;
        }

        private float Ease(float from,float to) => Mathf.SmoothStep(0,1,(TimeInShot-from)/(to-from));

        internal void Tick(float dt)
        {
            if (Results) return;
            TimeInShot+=dt;
            float t=TimeInShot;
            float approach=1-Ease(.5f,4.2f), depart=Ease(7.7f,11.3f);
            float x=1.6f-21*approach+23*depart;
            truck.localPosition=Vector3.right*x;
            foreach (var axle in axles)
                axle.localRotation=Quaternion.Euler(0,0,-x/.592f*Mathf.Rad2Deg);
            float tip=49*(Ease(4.2f,5.75f)-Ease(6.6f,7.65f));
            bed.localRotation=Quaternion.Euler(0,0,tip);
            float radians=tip*Mathf.Deg2Rad;
            float dx=2.55f*(Mathf.Cos(radians)-1), dy=.25f+2.55f*Mathf.Sin(radians);
            ram.localScale=new Vector3(1,Mathf.Sqrt(dx*dx+dy*dy),1);
            ram.localRotation=Quaternion.Euler(0,0,-Mathf.Atan2(dx,dy)*Mathf.Rad2Deg);
            float unload=Ease(4.88f,6.12f);
            load.localPosition=Vector3.right*(1.67f-1.6f*unload);
            load.localScale=Vector3.one*(1-unload);
            pile.localScale=Vector3.one*Ease(5.35f,6.67f);
            if (!tipped && t>=5.32f)
            {
                tipped=true;
                gravel.volume=.45f;
                gravel.pitch=.76f;
                if (gravel.clip) gravel.Play();
            }
            for(int i=0;i<stones.Length;i++)
            {
                float age=t-4.98f-i*.037f;
                var stone=stones[i];
                bool visible=age>=0 && age<.64f;
                if (stone.gameObject.activeSelf!=visible) stone.gameObject.SetActive(visible);
                if (!visible) continue;
                float lateral=Mathf.Sin(i*2.4f);
                stone.localPosition=new Vector3(-1.32f-age*(1.6f+i%7*.32f),
                    1.65f-age*(.42f+4.905f*age),lateral*(.57f+age));
                stone.localRotation=Quaternion.Euler(i*57,t*251,age*462);
            }
            motor.volume=.32f*Ease(.35f,2.4f)*(1-Ease(8.4f,10.4f));
            motor.pitch=.84f+.29f*(approach+depart);
            if (Results) motor.Stop();

            float zoom=Ease(0,4.8f);
            float retreat=Ease(7.8f,10.6f);
            var focus=new Vector3(-1.8f*retreat,1.64f+.76f*(Ease(4,5.6f)-Ease(6.5f,7.65f))-.84f*retreat,0);
            var eye=new Vector3(5.7f-zoom*1.7f-3*retreat,5.5f-zoom*1.85f,-16+zoom*5+4*retreat);
            eye=focus+(eye-focus)*Mathf.Max(1,1.32f/camera.aspect);
            camera.fieldOfView=41;
            camera.transform.SetPositionAndRotation(stage.transform.position+eye,Quaternion.LookRotation(focus-eye));
        }

        internal void Skip() => Tick(End-TimeInShot+.01f);

        internal void Dispose()
        {
            camera.transform.localPosition=position;
            camera.transform.localRotation=rotation;
            camera.fieldOfView=fov;
            stage.SetActive(false);
            Object.Destroy(stage);
            foreach(var mesh in meshes) Object.Destroy(mesh);
            Object.Destroy(paint);
        }
    }
}
