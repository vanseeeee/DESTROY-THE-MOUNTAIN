using UnityEngine;
using DestroyTheMountain.Player;

namespace DestroyTheMountain.Editor
{
    internal sealed class RigBuilder : StationGeometry
    {
        private static readonly Color Steel = new Color(.26f,.36f,.42f);
        private static readonly Color Light = new Color(.55f,1.3f,1.5f);
        private static readonly Color Paint = new Color(1,.32f,.025f);

        public Mesh Garage()
        {
            for (int s = -1; s <= 1; s += 2)
            {
                Beam(s*3.9f,.44f,0,.4f,.94f,8,Steel);
                for (int j=-8;j<=8;j++)
                    Beam(s*3.91f,2.4f,j*.47f,.19f,3.2f,.45f,Spruce*(j%2==0?1:.75f));
                for (int j=-1;j<=1;j++)
                {
                    Beam(s*3.8f,2.2f,j*3.86f,.36f,4.4f,.36f,Iron);
                    Beam(s*3.8f,.67f,j*3.86f,.4f,1.34f,.4f,Brass);
                    Beam(s*3.8f,1.05f,j*3.86f,.42f,.26f,.42f,Iron);
                    Beam(s*3.24f,3.83f,j*3.86f,.22f,1.65f,.24f,Brass,s*.78f);
                }
                Beam(s*2.08f,4.85f,0,4.51f,.21f,8.85f,Spruce,-s*.258f);
                for(int j=-7;j<=7;j++)
                    Beam(s*2.08f,4.97f,j*.6f,4.5f,.07f,.065f,Steel,-s*.258f);
                Beam(s*2.08f,4.85f,-4.45f,4.52f,.22f,.13f,Trim,-s*.258f);
                Beam(0,4.2f,s*3.9f,7.8f,.42f,.4f,Iron);
                Beam(0,3.96f,s*3.9f,4.5f,.08f,.21f,Light);
                Beam(s*2.24f,.014f,0,.105f,.024f,10,Trim);
                for(int j=0;j<4;j++)
                    Beam(s*(2.14f+j*.36f),4.2f,-4.13f,.19f,.36f,.08f,Brass,s*.48f);
            }
            // Twin chevrons above the drive-through bay.
            Beam(0,4.53f,-4.22f,2.45f,1.04f,.28f,Brass);
            Beam(0,4.53f,-4.39f,2.3f,.9f,.1f,Iron);
            for (int s=-1;s<=1;s+=2)
            for (int j=-1;j<=1;j++)
                Beam(j*.61f+s*.114f,4.53f,-4.49f,.123f,.55f,.08f,Trim,s*.66f);
            return mesh.Finish("Crawler bay");
        }

        // Axial rings for the bit and the road wheels. The local axis is Z or X.
        private void Drum(Vector3 p, float start, float end, float r0, float r1, Color tint, bool wheel=false)
        {
            const int count=24;
            Vector3 axis = wheel ? new Vector3(1,0,0) : new Vector3(0,0,1);
            Vector3 side = wheel ? new Vector3(0,0,-1) : new Vector3(1,0,0);
            Vector3 Point(int i) => side*Mathf.Cos(i*2*Mathf.PI/count)+Vector3.up*Mathf.Sin(i*2*Mathf.PI/count);
            var a=p+axis*start;
            var b=p+axis*end;
            for (int i=0;i<count;i++)
            {
                var u=Point(i);
                var v=Point(i+1);
                Quad(a+u*r0,a+v*r0,b+v*r1,b+u*r1,tint);
                int k=mesh.Vertex(a,tint);
                mesh.Vertex(a+v*r0,tint);
                mesh.Vertex(a+u*r0,tint);
                mesh.Triangle(k,k+1,k+2);
                k=mesh.Vertex(b,tint);
                mesh.Vertex(b+u*r1,tint);
                mesh.Vertex(b+v*r1,tint);
                mesh.Triangle(k,k+1,k+2);
            }
        }

        private static readonly Color Rubber = new Color(.013f,.024f,.034f);
        private static readonly Color Mint = new Color(.17f,1.52f,1.08f);

        // These parts share a local instrument plane, tilted toward the driver.
        public Mesh Console()
        {
            Beam(0,0,.085f,1.64f,.285f,.17f,Rubber);
            Beam(0,.141f,.077f,1.69f,.038f,.23f,Iron);
            Beam(0,.143f,-.044f,1.66f,.014f,.016f,Brass);
            Beam(0,-.139f,-.005f,1.66f,.026f,.044f,Steel);
            Beam(0,0,-.008f,.332f,.239f,.032f,Steel);
            Beam(0,0,-.024f,.315f,.223f,.023f,Spruce);
            Beam(0,0,-.037f,.296f,.199f,.012f,Rubber);
            // Small KM/H legend below the seven-segment windows.
            void Stroke(float x, float y, float length, float tilt=0) =>
                Beam(x,-.081f+y,-.047f,.003f,length,.004f,Light,tilt);
            Stroke(-.034f,0,.019f);
            Stroke(-.029f,.004f,.014f,-.79f);
            Stroke(-.029f,-.004f,.014f,.79f);
            Stroke(-.017f,0,.019f);
            Stroke(-.013f,.004f,.013f,.62f);
            Stroke(-.005f,.004f,.013f,-.62f);
            Stroke(-.001f,0,.019f);
            Stroke(.009f,0,.022f,-.41f);
            Stroke(.02f,0,.019f);
            Stroke(.032f,0,.019f);
            Stroke(.026f,0,.012f,1.57f);
            // Road markings flank the digital speed readout.
            for(int s=-1;s<=1;s+=2)
            {
                Beam(s*.111f,0,-.046f,.008f,.126f,.005f,Mint,s*.22f);
                for(int i=0;i<3;i++)
                    Beam(s*(.139f-.009f*i),-.04f+i*.042f,-.046f,.005f,.023f,.005f,Spruce*3,s*.22f);

                float x=s*.327f;
                Vector3 center=new Vector3(x,0,0);
                Drum(center,-.029f,.006f,.136f,.139f,Steel);
                Drum(center,-.036f,-.028f,.128f,.128f,Brass);
                Drum(center,-.042f,-.035f,.12f,.122f,Rubber);
                for(int i=0;i<=24;i++)
                {
                    float a=(210-i*10)*Mathf.PI/180;
                    bool major=i%4==0;
                    float radius=major?.094f:.102f;
                    Beam(x+radius*Mathf.Cos(a),radius*Mathf.Sin(a),-.046f,
                        major?.031f:.014f,major?.009f:.005f,.005f,
                        i>19 ? Paint*1.6f : s<0 ? Light : Mint,a);
                }
                // Three cutter flutes on the left, a cargo box on the right.
                if (s<0)
                {
                    for(int i=0;i<3;i++)
                        Beam(x,-.056f-i*.013f,-.048f,.05f-i*.012f,.008f,.005f,Light,.22f);
                }
                else
                {
                    Beam(x,-.067f,-.048f,.042f,.034f,.005f,Mint);
                    Beam(x,-.067f,-.052f,.007f,.034f,.003f,Spruce);
                }

                // Recessed vents, guarded toggle switches and corner fasteners.
                Beam(s*.572f,.03f,-.014f,.151f,.163f,.027f,Iron);
                for(int i=-2;i<=2;i++)
                    Beam(s*.572f,.03f+i*.027f,-.034f,.126f,.014f,.018f,Steel);
                for(int i=-1;i<=1;i++)
                {
                    Beam(s*.572f+i*.052f,-.089f,-.021f,.043f,.052f,.042f,Steel);
                    Beam(s*.572f+i*.052f,-.081f,-.047f,.035f,.029f,.026f,i==0?Paint:Rubber);
                }
                Beam(s*.727f,0,-.025f,.11f,.214f,.05f,Iron);
                for(int i=-1;i<=1;i++)
                    Drum(new Vector3(s*.727f,i*.061f,0),-.061f,-.049f,.019f,.021f,
                        i==1 ? Mint : i==0 ? Brass : Roof);
                for(int row=-1;row<=1;row+=2)
                    Drum(new Vector3(s*.481f,row*.106f,0),-.016f,.001f,.011f,.011f,Steel);
            }
            return mesh.Finish("Instrument cluster");
        }

        public Mesh Pointer()
        {
            Beam(.039f,0,0,.119f,.009f,.009f,new Color(2,.22f,.035f));
            Drum(new Vector3(0,0,0),-.012f,.008f,.018f,.018f,Steel);
            return mesh.Finish("Gauge needle");
        }

        public Mesh Stick()
        {
            Beam(0,.112f,0,.035f,.235f,.035f,Steel);
            for (int i=0;i<4;i++)
                Beam(0,.03f+i*.023f,0,.117f-i*.017f,.021f,.136f-i*.016f,Rubber);
            Beam(0,.243f,0,.083f,.19f,.095f,Iron);
            for(int i=0;i<5;i++)
                Beam(0,.172f+i*.023f,0,.093f,.014f,.103f,Rubber);
            Beam(0,.329f,0,.106f,.071f,.119f,Paint);
            Beam(0,.345f,0,.116f,.044f,.122f,Rubber);
            Beam(0,.373f,0,.047f,.022f,.062f,Roof*2);
            Beam(0,.341f,-.064f,.061f,.009f,.007f,Mint);
            return mesh.Finish("Track control");
        }

        public Mesh Digit(int value)
        {
            int[] masks = { 63,6,91,79,102,109,125,7,127,111 };
            for(int i=0;i<7;i++)
            {
                bool horizontal=i==0 || i==3 || i==6;
                float x=horizontal ? 0 : i<3 ? .029f : -.029f;
                float y=i==6 ? 0 : i==0 ? .061f : i==3 ? -.061f : i==1 || i==5 ? .031f : -.031f;
                Beam(x,y,0,horizontal?.05f:.012f,horizontal?.012f:.05f,.005f,
                    (masks[value] & (1<<i))!=0 ? Mint : Spruce*.37f);
            }
            return mesh.Finish("Speed "+value);
        }

        private void Cabin()
        {
            // Bucket seat, stitched spine, padded side bolsters and headrest.
            Beam(0,1.69f,-.3f,.82f,.24f,.94f,Rubber);
            Beam(0,2.1f,-.82f,.83f,1,.2f,Iron);
            Beam(0,2.73f,-.82f,.56f,.24f,.2f,Rubber);
            for(int i=0;i<7;i++) Beam(0,1.87f+i*.098f,-.703f,.49f,.084f,.09f,Spruce);
            Beam(0,1.761f,.978f,1.64f,.472f,.32f,Iron);
            Beam(0,1.885f,.732f,1.51f,.192f,.17f,Rubber);
            Beam(0,1.949f,.631f,1.52f,.022f,.04f,Paint);
            for (int i=-8;i<=8;i++)
                Beam(i*.078f,1.875f,.634f,.043f,.068f,.03f,Steel*.46f,.28f);
            for(int s=-1;s<=1;s+=2)
            {
                Beam(s*.347f,2.15f,-.685f,.154f,.86f,.23f,Rubber);
                Beam(s*.302f,2.15f,-.562f,.022f,.79f,.019f,Brass);
                Beam(s*.49f,1.82f,-.18f,.25f,.31f,1.13f,Iron);
                Beam(s*.49f,2f,-.34f,.258f,.089f,.68f,Rubber);
                Beam(s*.49f,1.976f,.302f,.245f,.062f,.262f,Brass);
                Beam(s*.921f,2.62f,.812f,.049f,1.11f,.097f,Iron);
                for(int j=-1;j<=1;j+=2)
                {
                    Beam(s*.91f,2.52f+j*.19f,.722f,.065f,.045f,.177f,Steel);
                    Beam(s*.802f,3.015f+j*.034f,.847f,.332f,.039f,.114f,Iron,s*.68f);
                }
                Beam(s*.91f,2.52f,.634f,.05f,.42f,.055f,Brass);
                Beam(s*.91f,2.52f,.634f,.058f,.21f,.064f,Rubber);
                Beam(s*.69f,3.095f,0,.059f,.07f,1.69f,Steel);
            }
            Beam(0,3.119f,.906f,1.93f,.114f,.165f,Iron);
            Beam(0,3.069f,.818f,.65f,.019f,.018f,Light);
        }

        public Mesh Belts()
        {
            for(int side=-1;side<=1;side+=2)
            for(int i=0;i<TrackLoop.Pads;i++)
            {
                int first=mesh.Points.Count;
                float x=side*TrackLoop.Offset;
                Beam(x,0,0,.82f,.108f,.209f,Iron*1.35f);
                Beam(x,-.063f,0,.74f,.035f,.055f,Steel*.7f);
                Beam(x+side*.415f,0,0,.034f,.064f,.106f,i%5==0 ? Brass : Steel);
                TrackLoop.Sample(i*TrackLoop.Length/TrackLoop.Pads,out float y,out float z,out float angle);
                for (int j=first;j<mesh.Points.Count;j++)
                    mesh.Points[j]=TrackLoop.Place(mesh.Points[j],y,z,Mathf.Sin(angle),Mathf.Cos(angle));
            }
            return mesh.Finish("Crawler belts");
        }

        public Mesh Emitter(bool annihilator)
        {
            Color core=annihilator ? new Color(1.65f,.26f,2.2f) : Light;
            var center=new Vector3(0,0,0);
            Drum(center,0,.31f,.68f,.71f,Steel);
            Drum(center,.31f,1.47f,.54f,.41f,Iron);
            for(int i=0;i<4;i++)
            {
                float z=.39f+i*.26f,r=.58f-i*.035f;
                Drum(center,z,z+.08f,r,r,core);
            }
            Drum(center,1.43f,1.66f,.49f,.42f,Brass);
            Drum(center,1.66f,1.77f,.35f,.3f,core);
            int fins=annihilator ? 8 : 4;
            for(int i=0;i<fins;i++)
            {
                float a=i*2*Mathf.PI/fins;
                float x=Mathf.Cos(a),y=Mathf.Sin(a);
                Beam(.63f*x,.63f*y,.96f,.15f,.23f,1.36f,annihilator ? Spruce : Paint,a);
                Beam(.68f*x,.68f*y,1.33f,.095f,.131f,.82f,Steel,a);
                Beam(.68f*x,.68f*y,1.78f,.107f,.14f,.12f,core,a);
            }
            return mesh.Finish(annihilator ? "Void array" : "Prism array");
        }

        public Mesh Drone()
        {
            var origin=new Vector3(0,0,0);
            Drum(origin,-.81f,.15f,.47f,.61f,Spruce);
            Drum(origin,-.93f,-.81f,.32f,.48f,Brass);
            Drum(origin,-.96f,-.93f,.25f,.25f,Light);
            for(int i=0;i<6;i++)
            {
                float a=i*Mathf.PI/3;
                float x=Mathf.Cos(a),y=Mathf.Sin(a);
                Beam(x*.59f,y*.59f,-.25f,.21f,.31f,1.06f,Paint,a);
                Beam(x*.59f,y*.59f,-.81f,.15f,.22f,.13f,Iron,a);
                Beam(x*.59f,y*.59f,-.9f,.082f,.16f,.06f,Light,a);
            }
            return mesh.Finish("Tunnel mole");
        }

        public Mesh Chassis()
        {
            Beam(0,.92f,0,2.58f,.78f,3.95f,Iron);
            Beam(0,1.31f,-.2f,2.98f,.39f,3.94f,Paint);
            Beam(0,1.68f,-1.37f,2.52f,.66f,1.26f,Spruce);
            Beam(0,1.66f,-2.035f,1.6f,.54f,.12f,Iron);
            for(int i=-5;i<=5;i++) Beam(i*.132f,1.66f,-2.11f,.058f,.41f,.08f,Steel);
            for (int s=-1;s<=1;s+=2)
            {
                float x=s*1.26f;
                Beam(x,.61f,0,.74f,.99f,3.13f,Iron);
                for(int i=-2;i<=2;i++)
                {
                    var center=new Vector3(x,.61f,i*.78f);
                    Drum(center,-.36f,.36f,.51f,.51f,Iron,true);
                    Drum(center,-.39f,.39f,.35f,.35f,Steel,true);
                    Drum(center,-.415f,.415f,.21f,.21f,Brass,true);
                    Drum(center,-.43f,.43f,.09f,.09f,Iron,true);
                }
                Beam(x,1.24f,0,.91f,.17f,4.23f,Brass);
                Beam(x,1.5f,.65f,.55f,.4f,2.56f,Paint);
                Beam(x,1.52f,1.97f,.46f,.27f,.1f,Iron);
                Beam(x,1.52f,2.04f,.33f,.17f,.06f,Light);
                Beam(s,2.3f,-.95f,.16f,1.86f,.16f,Iron);
                Beam(s,2.35f,.84f,.13f,1.84f,.13f,Brass);
                Beam(s,2.03f,-.07f,.08f,.075f,1.85f,Steel);
                Beam(s,1.72f,-2.04f,.32f,.16f,.12f,Roof*2);
                Beam(s*1.21f,2.36f,-1.58f,.18f,1.1f,.18f,Steel);
                Beam(s*1.21f,2.94f,-1.58f,.25f,.14f,.25f,Iron);
            }
            Beam(0,3.26f,0,2.49f,.18f,2.42f,Paint);
            Beam(0,3.16f,0,2.34f,.09f,2.37f,Iron);
            Cabin();
            Drum(new Vector3(0,1.25f,0),1.45f,2.33f,.61f,.56f,Steel);
            return mesh.Finish("Boreal crawler");
        }

        // Local origin is the back of the rotating head. The chromed rod
        // remains inside the fixed bearing even at full extension.
        public Mesh Spindle()
        {
            var axis=new Vector3(0,0,0);
            Drum(axis,-1.49f,-.21f,.31f,.31f,new Color(.53f,.68f,.78f));
            Drum(axis,-.24f,-.18f,.39f,.39f,Iron);
            Drum(axis,-.18f,-.11f,.39f,.46f,Brass);
            Drum(axis,-.11f,.02f,.46f,.65f,Steel);
            for (int i=0;i<5;i++)
            {
                float z=-.43f-i*.18f;
                Drum(axis,z,z+.034f,.322f,.322f,Iron);
                Drum(axis,z+.034f,z+.049f,.322f,.322f,Brass);
            }
            return mesh.Finish("Hydraulic spindle");
        }

        public Mesh Rotor()
        {
            var origin=new Vector3(0,0,0);
            var edge=new Color(.79f,.89f,.96f);
            var blue=new Color(.085f,.147f,.205f);
            Drum(origin,0,.17f,.83f,.93f,Iron);
            Drum(origin,.17f,.30f,.93f,.93f,Paint);
            Drum(origin,.30f,.36f,.93f,.86f,Brass);
            Drum(origin,.36f,.395f,.82f,.81f,Rubber);
            Drum(origin,.395f,.425f,.80f,.76f,Steel);
            // The spindle ends inside the collar and pilot. Share the rings at the seam.
            const int count=64;
            int start=mesh.Points.Count;
            for (int i=0;i<count;i++)
            {
                float a=i*2*Mathf.PI/count;
                var radial=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0);
                int k=mesh.Vertex(radial*.684f+new Vector3(0,0,.425f),blue);
                mesh.Vertex(radial*.107f+new Vector3(0,0,2.14f),blue);
                int next=start+2*((i+1)%count);
                mesh.Triangle(k,next,k+1);
                mesh.Triangle(k+1,next,next+1);
            }
            for (int i=0;i<12;i++)
            {
                float a=i*Mathf.PI/6;
                var bolt=new Vector3(.865f*Mathf.Cos(a),.865f*Mathf.Sin(a),0);
                Drum(bolt,.34f,.374f,.041f,.029f,Iron);
            }

            // Sweep a bevelled cutting edge along two tapered flights. Share normals
            // along the helix, keeping the honed edges sharp across its width.
            float[] phase={-.79f,-.41f,-.24f,-.14f,.13f,.29f,.58f,.87f};
            float[] profile={-.23f,.78f,1,1,1,.87f,.24f,-.23f};
            Color[] finish={Steel,edge,Brass,new Color(.42f,.57f,.68f),Trim,Brass,Iron};
            const int steps=112;
            Vector3 Flight(int arm,int step,int section)
            {
                float t=step/(float)steps;
                float z=.38f+1.77f*t;
                float a=arm*Mathf.PI+8.8f*t+1.8f*t*t+phase[section];
                float height=(.35f-.266f*t)*Mathf.Min(1,Mathf.Min(step*.19f,(steps-step)*.21f));
                float r=.684f-(z-.425f)*.577f/1.715f + height*profile[section];
                return new Vector3(r*Mathf.Cos(a),r*Mathf.Sin(a),z);
            }
            for(int arm=0;arm<2;arm++)
            for(int side=0;side<finish.Length;side++)
            for(int i=0;i<=steps;i++)
            {
                int k=mesh.Vertex(Flight(arm,i,side),finish[side]);
                mesh.Vertex(Flight(arm,i,side+1),finish[side]);
                if(i==0) continue;
                mesh.Triangle(k-2,k-1,k);
                mesh.Triangle(k,k-1,k+1);
            }
            Drum(origin,2.075f,2.153f,.16f,.146f,Iron);
            Drum(origin,2.153f,2.19f,.146f,.136f,Brass);
            Drum(origin,2.19f,2.39f,.136f,.012f,edge);
            return mesh.Finish("Spiral cutter");
        }
    }
}
