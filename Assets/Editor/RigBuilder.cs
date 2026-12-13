using UnityEngine;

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
                for (int i=-7;i<=7;i++)
                    Beam(x,.085f,i*.24f,.82f,.15f,.185f,Iron*1.5f);
                for(int j=-1;j<=1;j+=2)
                for(int i=-2;i<=2;i++)
                {
                    float a=i*.49f;
                    Beam(x,.6f+.5f*Mathf.Sin(a),j*(1.55f+.51f*Mathf.Cos(a)),.82f,.16f,.16f,Steel*.46f);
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
            Beam(0,2.08f,-.8f,.86f,1.02f,.24f,Iron);
            Beam(0,1.9f,.79f,1.7f,.39f,.42f,Iron);
            for (int i=-2;i<=2;i++)
                Beam(i*.25f,2.101f,.75f,.17f,.025f,.17f,i==0?Brass:Light);
            Drum(new Vector3(0,1.25f,0),1.45f,2.33f,.61f,.56f,Steel);
            return mesh.Finish("Boreal crawler");
        }

        public Mesh Rotor()
        {
            var origin=new Vector3(0,0,0);
            Drum(origin,0,.32f,.86f,.86f,Paint);
            Drum(origin,.32f,2.09f,.78f,.09f,Steel);
            for(int j=0;j<3;j++)
            for(int i=0;i<14;i++)
            {
                float a=j*2.094395f+i*.30f;
                float r=.83f-i*.047f;
                Beam(Mathf.Cos(a)*r,Mathf.Sin(a)*r,.39f+i*.122f,.28f,.33f,.175f,
                    i%3==0 ? Brass : Iron,a);
            }
            Drum(origin,2.04f,2.28f,.17f,.034f,Brass);
            return mesh.Finish("Spiral cutter");
        }
    }
}
