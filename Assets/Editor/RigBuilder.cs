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

        // Rounded sheet metal panels. Share normals around the corners, split
        // them at the shoulder so the bevel catches a separate highlight.
        private void Shell(float x,float y,float z,float width,float height,float length,
            float radius,float bevel,Color color)
        {
            const int arc=5, count=4*arc;
            Vector3 Point(int i,float inset,float level)
            {
                int corner=i/arc;
                float angle=(corner+(i%arc)/(float)(arc-1))*Mathf.PI*.5f;
                float cx=(corner==0 || corner==3 ? 1 : -1)*(width*.5f-radius);
                float cz=(corner<2 ? 1 : -1)*(length*.5f-radius);
                return new Vector3(x+cx+(radius-inset)*Mathf.Cos(angle),y+level,
                    z+cz+(radius-inset)*Mathf.Sin(angle));
            }
            float half=height*.5f;
            void Band(float low,float high,float bottom,float top,Color tint)
            {
                int start=mesh.Points.Count;
                for(int i=0;i<count;i++)
                {
                    int k=mesh.Vertex(Point(i,bottom,low),tint);
                    mesh.Vertex(Point(i,top,high),tint);
                    int n=start+2*((i+1)%count);
                    mesh.Triangle(k,k+1,n);
                    mesh.Triangle(n,k+1,n+1);
                }
            }
            Band(-half,-half+bevel,bevel,0,color*.72f);
            Band(-half+bevel,half-bevel,0,0,color);
            Band(half-bevel,half,0,bevel,color*1.14f);
            for(int s=-1;s<=1;s+=2)
            {
                int center=mesh.Vertex(new Vector3(x,y+s*half,z),color);
                for(int i=0;i<count;i++) mesh.Vertex(Point(i,bevel,s*half),color);
                for(int i=0;i<count;i++)
                {
                    int a=center+1+i,b=center+1+(i+1)%count;
                    mesh.Triangle(center,s>0 ? b : a,s>0 ? a : b);
                }
            }
        }

        private void Bodywork()
        {
            var ivory=new Color(.97f,.81f,.5f);
            var teal=new Color(.018f,.105f,.125f);
            Shell(0,1.35f,0,3.32f,.22f,4.24f,.32f,.045f,Paint);
            Shell(0,1.79f,-1.47f,3.12f,.76f,1.36f,.31f,.09f,teal);
            Shell(0,2.18f,-1.49f,3.04f,.16f,1.29f,.30f,.045f,Paint);
            Shell(0,2.63f,-1,2.07f,1.09f,.32f,.13f,.04f,Iron);
            Beam(0,2.64f,-1.17f,1.72f,.66f,.045f,Spruce);
            for(int j=-2;j<=2;j++) Beam(0,2.64f+j*.124f,-1.204f,1.65f,.052f,.05f,Steel);

            // Louvered access cover between the two exhaust stacks.
            Shell(0,2.273f,-1.675f,1.56f,.071f,.59f,.112f,.023f,Rubber);
            for(int j=-5;j<=5;j++) Beam(j*.126f,2.319f,-1.675f,.062f,.044f,.44f,Steel);

            // Recessed radiator and a low striped counterweight.
            Beam(0,1.8f,-2.16f,1.65f,.49f,.062f,Rubber);
            for(int i=-3;i<=3;i++) Beam(0,1.8f+i*.061f,-2.21f,1.54f,.024f,.05f,Steel);
            Shell(0,1.23f,-2.03f,2.42f,.34f,.52f,.18f,.06f,Iron);
            for(int s=-1;s<=1;s+=2)
            {
                for(int i=0;i<5;i++) Beam(s*(.16f+i*.19f),1.23f,-2.30f,.09f,.255f,.027f,Brass,s*.61f);
                float x=s*1.30f;
                // Split fenders with service hatches and intake slots.
                Shell(x,1.69f,.59f,.83f,.55f,2.89f,.218f,.081f,Paint);
                Shell(x,1.51f,.59f,.85f,.112f,2.91f,.225f,.022f,teal);
                Shell(x,1.60f,.59f,.841f,.056f,2.905f,.22f,.012f,ivory);
                Beam(s*1.721f,1.765f,-.21f,.028f,.232f,.82f,Iron);
                for(int j=-3;j<=3;j++) Beam(s*1.744f,1.765f,-.21f+j*.104f,.044f,.19f,.044f,Steel);
                for(int j=-1;j<=1;j++) Beam(s*1.722f,1.76f,1.34f+j*.137f,.028f,.194f,.065f,ivory);
                Shell(x,1.982f,1.36f,.56f,.063f,.72f,.11f,.018f,Iron);
                for(int j=-2;j<=2;j++) Beam(x,2.02f,1.36f+j*.115f,.45f,.027f,.049f,Steel);
                // Paired lamps, bezels and marker lenses.
                var lamp=new Vector3(x,1.72f,0);
                Drum(lamp,1.98f,2.075f,.223f,.215f,Rubber);
                Drum(lamp,2.075f,2.11f,.20f,.172f,ivory);
                Drum(lamp,2.11f,2.13f,.147f,.135f,Light);
                Beam(s*1.05f,1.8f,-2.16f,.31f,.22f,.08f,Iron);
                Beam(s*1.05f,1.8f,-2.21f,.24f,.125f,.05f,new Color(2,.043f,.017f));

                Beam(s*1.564f,1.82f,-1.47f,.036f,.38f,.58f,Rubber);
                for(int j=-2;j<=2;j++) Beam(s*1.59f,1.82f+j*.067f,-1.47f,.04f,.031f,.51f,Steel);
                Beam(s*1.58f,2.085f,-1.47f,.05f,.046f,.61f,Brass);

                // Stacked exhaust shields and upturned dark outlets.
                Shell(x,2.64f,-1.56f,.36f,.85f,.36f,.175f,.037f,Steel);
                for(int j=-1;j<=1;j++) Shell(x,2.67f+j*.25f,-1.56f,.38f,.085f,.38f,.185f,.015f,Iron);
                Shell(x,3.13f,-1.56f,.235f,.25f,.235f,.115f,.024f,Iron);
                Shell(x,3.245f,-1.56f,.27f,.071f,.27f,.13f,.017f,Rubber);
                Beam(s,2.4f,-.95f,.16f,1.62f,.16f,Iron);
                Beam(s,2.43f,.84f,.13f,1.53f,.13f,Brass);
                Beam(s,2.03f,-.07f,.08f,.075f,1.85f,Steel);
                Beam(s,2.94f,.84f,.153f,.24f,.16f,Iron);
                Beam(s*1.06f,2.7f,.77f,.39f,.045f,.055f,Iron);
                Shell(s*1.244f,2.63f,.78f,.15f,.314f,.116f,.05f,.018f,Iron);
                Beam(s*1.244f,2.63f,.716f,.12f,.25f,.016f,Steel);
            }
            Shell(0,3.159f,0,2.48f,.132f,2.39f,.30f,.038f,Iron);
            Shell(0,3.294f,-.015f,2.63f,.197f,2.60f,.355f,.064f,Paint);
            Shell(0,3.41f,-.12f,1.79f,.104f,1.46f,.28f,.039f,teal);
            Beam(0,3.274f,1.295f,1.61f,.155f,.11f,Iron);
            for(int j=-4;j<=4;j++) Beam(j*.166f,3.274f,1.36f,.136f,.085f,.032f,Light);
        }

        public Mesh Chassis()
        {
            Beam(0,.92f,0,2.58f,.78f,3.95f,Iron);
            Bodywork();
            Shell(0,1.807f,1.355f,1.81f,.464f,.68f,.18f,.08f,Spruce);
            for(int i=-4;i<=4;i++) Beam(i*.154f,1.88f,1.705f,.079f,.181f,.043f,Steel);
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
            }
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
