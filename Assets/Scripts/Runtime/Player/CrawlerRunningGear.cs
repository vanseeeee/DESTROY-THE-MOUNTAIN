using UnityEngine;

namespace DestroyTheMountain.Player
{
    // One dynamic mesh for both belts. Positive travel carries the bottom run aft.
    public static class TrackLoop
    {
        public const int Pads = 40;
        public const float Offset = 1.26f;
        private const float Half = 1.55f, Radius = .526f;
        private const float Straight = 2*Half, Bend = Mathf.PI*Radius;
        public const float Length = 2*(Straight+Bend);

        // Coordinates in the YZ plane. The return value also carries the direction of the outward normal.
        public static void Sample(float distance, out float y, out float z, out float angle)
        {
            float t = distance - Length*Mathf.FloorToInt(distance/Length);
            if (t < Straight) { y = .61f-Radius; z = Half-t; angle=0; return; }
            t -= Straight;
            if (t < Bend)
            {
                angle = t/Radius;
                y = .61f-Radius*Mathf.Cos(angle);
                z = -Half-Radius*Mathf.Sin(angle);
                return;
            }
            t -= Bend;
            if (t < Straight) { y=.61f+Radius; z=t-Half; angle=Mathf.PI; return; }
            angle = Mathf.PI+(t-Straight)/Radius;
            y = .61f-Radius*Mathf.Cos(angle);
            z = Half-Radius*Mathf.Sin(angle);
        }

        public static Vector3 Place(Vector3 p,float y,float z,float sin,float cos) =>
            new Vector3(p.x,y+p.y*cos-p.z*sin,z+p.y*sin+p.z*cos);
    }

    public sealed class CrawlerRunningGear : MonoBehaviour
    {
        [SerializeField] private Transform carriage;
        [SerializeField] private MeshFilter belts;
        private Mesh animated;
        private Vector3[] source, points;
        private float left, right, pitch, roll, heave, verticalRate;
        public Transform Frame => carriage;

        private void Awake()
        {
            animated = belts.mesh;
            animated.MarkDynamic();
            source = animated.vertices;
            points = new Vector3[source.Length];
            // Undo the baked rest pose once so every subsequent pose uses local pad coordinates.
            Pose(true);
        }

        private void Pose(bool inverse)
        {
            int stride = source.Length/(2*TrackLoop.Pads);
            for (int pad=0;pad<2*TrackLoop.Pads;pad++)
            {
                float phase = pad < TrackLoop.Pads ? left : right;
                TrackLoop.Sample((pad%TrackLoop.Pads)*TrackLoop.Length/TrackLoop.Pads+phase,
                    out float y,out float z,out float angle);
                float sin=Mathf.Sin(angle),cos=Mathf.Cos(angle);
                for (int j=pad*stride;j<(pad+1)*stride;j++)
                {
                    if (inverse) source[j]=TrackLoop.Place(source[j]-new Vector3(0,y,z),0,0,-sin,cos);
                    else points[j]=TrackLoop.Place(source[j],y,z,sin,cos);
                }
            }
            if (inverse) return;
            animated.vertices=points;
            animated.RecalculateNormals();
        }

        private float Ground(float x,float z)
        {
            Vector3 start=transform.TransformPoint(new Vector3(x,1.3f,z));
            return Physics.Raycast(start,Vector3.down,out var hit,2.4f) ?
                Mathf.Clamp(1.3f-hit.distance,-.85f,.85f) : -.85f;
        }

        public void Step(Vector3 velocity,float yawRate,float dt)
        {
            float travel=Vector3.Dot(velocity,transform.forward)*dt;
            float differential=yawRate*Mathf.Deg2Rad*TrackLoop.Offset*dt;
            if (Mathf.Abs(travel)+Mathf.Abs(differential)>.0001f)
            {
                left=Mathf.Repeat(left+travel+differential,TrackLoop.Length);
                right=Mathf.Repeat(right+travel-differential,TrackLoop.Length);
                Pose(false);
            }
            float lf=Ground(-.92f,1.18f),rf=Ground(.92f,1.18f);
            float lb=Ground(-.92f,-1.18f),rb=Ground(.92f,-1.18f);
            float blend=1-Mathf.Exp(-9*dt);
            pitch=Mathf.Lerp(pitch,Mathf.Atan2(lb+rb-lf-rf,4.72f)*Mathf.Rad2Deg,blend);
            roll=Mathf.Lerp(roll,Mathf.Atan2(rf+rb-lf-lb,3.68f)*Mathf.Rad2Deg,blend);
            float target=Mathf.Clamp((lf+rf+lb+rb)*.25f,-.12f,.18f);
            heave=Mathf.SmoothDamp(heave,target,ref verticalRate,.135f,2,dt);
            carriage.localPosition=Vector3.up*heave;
            carriage.localRotation=Quaternion.Euler(pitch,0,roll);
        }

        public void ResetPose()
        {
            verticalRate=heave=pitch=roll=0;
            carriage.localPosition=Vector3.zero;
            carriage.localRotation=Quaternion.identity;
        }

        private void OnDestroy() { if (animated) Destroy(animated); }
    }
}
